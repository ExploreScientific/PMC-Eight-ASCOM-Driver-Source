<#
  Minimal Alpaca front for a 32-bit ASCOM COM telescope driver, for the
  Cider flip test (alpaca_flip_test.py + Cider). Stands in for ASCOM Remote
  Server. Serves telescope device 0 on 127.0.0.1:<Port>, one request at a time,
  Connection: close. Properties by name (IDispatch is case-insensitive), the few
  methods the test uses, ASCOM errors passed through as Alpaca error numbers.

  Must run in 32-bit PowerShell:
    C:\Windows\SysWOW64\WindowsPowerShell\v1.0\powershell.exe -File alpaca-bridge.ps1
#>
param(
    [string]$ProgId = "ASCOM.ES_PMC8.Telescope",
    [int]$Port = 11111,
    [string]$Log = "$PSScriptRoot\bridge.log"
)
$ErrorActionPreference = 'Stop'
$inv = [Globalization.CultureInfo]::InvariantCulture
$BF = [Reflection.BindingFlags]

function Write-Log([string]$m) { Add-Content -Path $Log -Value ("{0:HH:mm:ss.fff} {1}" -f (Get-Date), $m) }

"" | Set-Content $Log
Write-Log ("bridge start, {0}-bit, {1} on 127.0.0.1:{2}" -f ([IntPtr]::Size * 8), $ProgId, $Port)
if ([IntPtr]::Size -ne 4) { Write-Log "NOT 32-bit: the driver will not load"; exit 1 }

$t = New-Object -ComObject $ProgId
Write-Log ("driver created: " + $t.Description)
$serverTxn = 0

function ConvertTo-JsonValue($v) {
    if ($null -eq $v) { return 'null' }
    if ($v -is [bool]) { if ($v) { return 'true' } else { return 'false' } }
    if ($v -is [datetime]) { return '"' + $v.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss.fffZ", $inv) + '"' }
    if ($v -is [double] -or $v -is [single] -or $v -is [decimal]) { return ([double]$v).ToString("R", $inv) }
    if ($v -is [int] -or $v -is [long] -or $v -is [int16] -or $v -is [byte]) { return ([long]$v).ToString($inv) }
    if ($v -is [Enum]) { return ([int]$v).ToString($inv) }
    if ($v -is [string]) { return (ConvertTo-Json $v -Compress) }
    try { return ([int]$v).ToString($inv) } catch { return (ConvertTo-Json ([string]$v) -Compress) }
}

function Get-Form([string]$s) {
    $h = @{}
    if (-not $s) { return $h }
    foreach ($pair in $s.Split('&')) {
        if (-not $pair) { continue }
        $kv = $pair.Split('=', 2)
        $k = [Uri]::UnescapeDataString($kv[0].Replace('+', ' ')).ToLowerInvariant()
        $v = if ($kv.Count -gt 1) { [Uri]::UnescapeDataString($kv[1].Replace('+', ' ')) } else { "" }
        $h[$k] = $v
    }
    return $h
}

function Get-ErrorParts($ex) {
    while ($ex.InnerException) { $ex = $ex.InnerException }
    $hr = [int64]($ex.HResult -band 0xFFFFFFFF)
    $num = 0x500
    if (($hr -band 0xFFFF0000) -eq 0x80040000) { $num = [int]($hr -band 0xFFFF) }
    if ($num -lt 0x400 -or $num -gt 0xFFF) { $num = 0x500 }
    return @($num, $ex.Message)
}

function Invoke-Telescope([string]$verb, [string]$member, $form) {
    switch ($verb + ' ' + $member) {
        'PUT connect'     { $t.Connected = $true; return $null }
        'PUT disconnect'  { $t.Connected = $false; return $null }
        'GET connecting'  { return $false }
        'PUT connected'   { $t.Connected = ($form['connected'] -eq 'true'); return $null }
        'PUT tracking'    { $t.Tracking  = ($form['tracking'] -eq 'true'); return $null }
        'PUT unpark'      { $t.Unpark(); return $null }
        'PUT park'        { $t.Park(); return $null }
        'PUT abortslew'   { $t.AbortSlew(); return $null }
        'PUT synctocoordinates' {
            $t.SyncToCoordinates([double]::Parse($form['rightascension'], $inv), [double]::Parse($form['declination'], $inv)); return $null }
        'PUT slewtocoordinatesasync' {
            $t.SlewToCoordinatesAsync([double]::Parse($form['rightascension'], $inv), [double]::Parse($form['declination'], $inv)); return $null }
    }
    if ($verb -eq 'GET') {
        # PowerShell's adapter matches names case-insensitively; .NET reflection would not.
        $prop = $t.PSObject.Properties[$member]
        if ($null -eq $prop) { throw (New-Object System.NotImplementedException ("bridge: no property " + $member)) }
        return $prop.Value
    }
    throw (New-Object System.NotImplementedException ("bridge: PUT " + $member + " not supported"))
}

$listener = New-Object System.Net.Sockets.TcpListener ([Net.IPAddress]::Parse('127.0.0.1')), $Port
$listener.Start()
Write-Log "listening"

while ($true) {
    $client = $listener.AcceptTcpClient()
    try {
        $client.ReceiveTimeout = 5000
        $stream = $client.GetStream()
        $reader = New-Object System.IO.StreamReader($stream, [Text.Encoding]::ASCII, $false, 8192, $true)
        $requestLine = $reader.ReadLine()
        if (-not $requestLine) { continue }
        $len = 0
        while ($true) {
            $line = $reader.ReadLine()
            if ($null -eq $line -or $line -eq '') { break }
            if ($line -match '^(?i)content-length:\s*(\d+)') { $len = [int]$Matches[1] }
        }
        $body = ''
        if ($len -gt 0) {
            $buf = New-Object char[] $len; $got = 0
            while ($got -lt $len) { $n = $reader.Read($buf, $got, $len - $got); if ($n -le 0) { break }; $got += $n }
            $body = New-Object string ($buf, 0, $got)
        }
        $parts = $requestLine.Split(' ')
        $verb = $parts[0].ToUpperInvariant()
        $path, $query = $parts[1].Split('?', 2)
        $form = if ($verb -eq 'PUT') { Get-Form $body } else { Get-Form $query }
        $ctid = 0; [void][int]::TryParse([string]$form['clienttransactionid'], [ref]$ctid)
        $serverTxn++

        $status = 200; $json = $null
        $p = $path.ToLowerInvariant().TrimEnd('/')
        if ($p -eq '/management/apiversions') {
            $json = '{"Value":[1],"ClientTransactionID":' + $ctid + ',"ServerTransactionID":' + $serverTxn + '}'
        } elseif ($p -eq '/management/v1/configureddevices') {
            $json = '{"Value":[{"DeviceName":"ES_PMC8 (COM bridge)","DeviceType":"Telescope","DeviceNumber":0,"UniqueID":"es-pmc8-com-bridge"}],"ClientTransactionID":' + $ctid + ',"ServerTransactionID":' + $serverTxn + '}'
        } elseif ($p -match '^/api/v1/telescope/0/([a-z]+)$') {
            $member = $Matches[1]
            $err = 0; $msg = ''; $val = 'null'
            try {
                $val = ConvertTo-JsonValue (Invoke-Telescope $verb $member $form)
            } catch {
                $e = Get-ErrorParts $_.Exception; $err = $e[0]; $msg = $e[1]
                $line = "{0} {1} -> error 0x{2:X}: {3}" -f $verb, $member, $err, $msg
                if ($verb -eq 'PUT' -or $line -ne $script:lastErr) { Write-Log $line; $script:lastErr = $line }
            }
            if ($verb -eq 'PUT' -and $err -eq 0) { Write-Log ("PUT {0} {1}" -f $member, $body) }
            $json = '{"Value":' + $val + ',"ClientTransactionID":' + $ctid + ',"ServerTransactionID":' + $serverTxn +
                    ',"ErrorNumber":' + $err + ',"ErrorMessage":' + (ConvertTo-Json ([string]$msg) -Compress) + '}'
        } else {
            $status = 400; $json = '"not served by the bridge"'
        }
        $bytes = [Text.Encoding]::UTF8.GetBytes($json)
        $reason = if ($status -eq 200) { 'OK' } else { 'Bad Request' }
        $head = "HTTP/1.1 $status $reason`r`nContent-Type: application/json; charset=utf-8`r`nContent-Length: $($bytes.Length)`r`nConnection: close`r`n`r`n"
        $hb = [Text.Encoding]::ASCII.GetBytes($head)
        $stream.Write($hb, 0, $hb.Length); $stream.Write($bytes, 0, $bytes.Length); $stream.Flush()
    } catch {
        Write-Log ("request failed: " + $_.Exception.Message)
    } finally {
        $client.Close()
    }
}
