' Offline check for the meridian sync fix (SYNC-PIER-FIX.md).
' The conversion functions come word for word from Driver.vb (see run.py -> Extracted.g.vb);
' this file is only the stub mount and the checks.

Namespace ASCOM
    Public Class InvalidOperationException
        Inherits System.Exception
        Public Sub New(msg As String)
            MyBase.New(msg)
        End Sub
    End Class
End Namespace

Public Enum PierSide
    pierEast = 0
    pierUnknown = -1
    pierWest = 1
End Enum

Public Class StubLogger
    Public Sub LogMessage(a As String, b As String)
    End Sub
End Class

Partial Public Class Telescope
    Friend Shared SiteLatitudeValue As Double
    Friend Shared MountRACounts As Long = 4608000   ' G-11 default
    Friend Shared MountDECCounts As Long = 4608000
    Friend Shared ScottyMount As Boolean
    Friend Shared MSROMount As Boolean
    Private TL As New StubLogger
    Public StubLST As Double
    Public StubDECCounts As Int32

    Public ReadOnly Property SiderealTime() As Double
        Get
            Return StubLST
        End Get
    End Property

    Private Function GetDECMotorPosition() As Int32
        Return StubDECCounts
    End Function
End Class

Module Harness
    Private Pass As Integer
    Private Fail As Integer
    Private ReadOnly T As New Telescope

    Private Sub Check(ok As Boolean, what As String)
        If ok Then
            Pass += 1
        Else
            Fail += 1
            Console.WriteLine("  FAIL: " & what)
        End If
    End Sub

    Private Function Wrap24(h As Double) As Double
        While h >= 24 : h -= 24 : End While
        While h < 0 : h += 24 : End While
        Return h
    End Function

    Private Function RADiffSec(a As Double, b As Double) As Double
        Dim d As Double = a - b
        While d > 12 : d -= 24 : End While
        While d <= -12 : d += 24 : End While
        Return Math.Abs(d) * 3600
    End Function

    ' Where a slew to (ra, dec) leaves the counts: the existing slew code, unchanged.
    Private Sub SlewCounts(ra As Double, dec As Double, ByRef raC As Int32, ByRef decC As Int32)
        raC = T.RA_to_MotorCounts(ra)
        decC = T.DEC_to_MotorCounts(dec, T.SlewDestinationSideOfPier(ra, dec))
    End Sub

    ' The old sync (the bug): fold from the solve's hour angle.
    Private Sub OldSyncCounts(ra As Double, dec As Double, ByRef raC As Int32, ByRef decC As Int32)
        SlewCounts(ra, dec, raC, decC)
    End Sub

    ' One sync scenario. The tube was slewed to (ra0, dec0) and then tracked trackH hours (the counts
    ' move, the pier does not). The solve then reports (raS, decS). Returns True if the sync was accepted.
    Private Function Scenario(label As String, lst As Double, ra0 As Double, dec0 As Double, trackH As Double,
                              raS As Double, decS As Double, expectAccept As Boolean,
                              Optional expectOldFlip As Boolean = False) As Boolean
        Dim curRA As Int32, curDEC As Int32
        T.StubLST = lst
        SlewCounts(ra0, dec0, curRA, curDEC)
        ' tracking: HA grows; RA counts move by the HA change (negated in the south)
        Dim trackCounts As Int32 = CInt(trackH * Telescope.MountRACounts / 24) * If(Telescope.SiteLatitudeValue < 0, -1, 1)
        curRA += trackCounts
        T.StubLST = Wrap24(lst + trackH)

        Dim newRA As Int32, newDEC As Int32, dRA As Long, dDEC As Long, note As String = ""
        Dim ok As Boolean = T.ComputeSyncCounts(raS, decS, T.StubLST, curRA, curDEC, newRA, newDEC, dRA, dDEC, note)
        Dim solveHA As Double = T.StubLST - raS
        If solveHA > 12 Then solveHA -= 24
        If solveHA <= -12 Then solveHA += 24
        Console.WriteLine(String.Format("  {0,-58} solveHA {1,7:F3}h curDEC {2,9} -> newDEC {3,9} dRA {4,7} dDEC {5,7} {6}",
                                        label, solveHA, curDEC, newDEC, dRA, dDEC, If(ok, "ACCEPT", "REFUSE")))
        Check(ok = expectAccept, label & ": expected " & If(expectAccept, "accept", "refuse") & " (" & note & ")")

        If ok Then
            ' pier kept: DEC count sign unchanged
            Check((newDEC >= 0) = (curDEC >= 0), label & ": DEC sign changed (" & curDEC & " -> " & newDEC & ")")
            ' round trip through the driver's own inverse, with the mount now reporting the new DEC count
            T.StubDECCounts = newDEC
            Dim raBack As Double = T.MotorCounts_to_RA(newRA)
            Dim decBack As Double = T.MotorCounts_to_DEC(newDEC)
            Check(RADiffSec(raBack, raS) < 0.05, label & ": RA round trip " & raBack & " vs " & raS)
            Check(Math.Abs(decBack - decS) < 0.0003, label & ": DEC round trip " & decBack & " vs " & decS)
            ' and it is a small correction
            Check(Math.Abs(dRA) <= Telescope.MountRACounts \ 24 AndAlso Math.Abs(dDEC) <= Telescope.MountDECCounts \ 36, label & ": delta too big")
        End If

        If expectOldFlip Then
            ' show the bug: the old sync would have written the other pier's DEC sign
            Dim oRA As Int32, oDEC As Int32
            OldSyncCounts(raS, decS, oRA, oDEC)
            Check((oDEC >= 0) <> (curDEC >= 0), label & ": expected the OLD sync to flip the pier (it did not - scenario not near enough the meridian)")
        End If
        Return ok
    End Function

    Private Sub RunSite(lat As Double)
        Telescope.SiteLatitudeValue = lat
        Dim hemi As String = If(lat >= 0, "north", "south")
        Dim dec As Double = If(lat >= 0, 35.0, -35.0)
        Dim lst As Double = 10.0
        Dim m As Double = 1.0 / 60   ' one minute of RA in hours
        Dim e As Double = 2.0 / 60   ' two arcmin of DEC
        Console.WriteLine("== " & hemi & " (lat " & lat & "), G-11 counts")

        ' 1. tube slewed east of the meridian (HA -0.1h), tracked across it to HA +0.05h: solve lands
        '    just past the meridian, tube still on its pre-flip pier.
        Scenario(hemi & ": tracked past meridian, solve HA +", lst, Wrap24(lst + 0.1), dec, 0.15, Wrap24(lst + 0.1 + 2 * m), dec + e, True, True)
        ' 2. just after a flip: slewed to HA +0.02h (other pier), solve lands a few minutes east (HA -)
        Scenario(hemi & ": just after flip, solve HA -", lst, Wrap24(lst - 0.02), dec, 0.0, Wrap24(lst + 3 * m), dec - e, True, True)
        ' 3. mirror: pier for HA<0 with the solve just west; and pier for HA>0 with the solve just east
        Scenario(hemi & ": HA<0 pier, solve a few min west", lst, Wrap24(lst + 0.03), dec, 0.0, Wrap24(lst - 3 * m), dec, True, True)
        Scenario(hemi & ": HA>0 pier, solve a few min east", lst, Wrap24(lst - 0.03), dec, 0.0, Wrap24(lst + 3 * m), dec, True, True)
        ' 4. ordinary sync far from the meridian: same answer as the old code
        For Each ha As Double In {-3.0, 3.0}
            Dim ra0 As Double = Wrap24(lst - ha)
            Dim raS As Double = Wrap24(ra0 + 1.5 * m)
            If Scenario(hemi & ": normal sync at HA " & ha.ToString("+0;-0"), lst, ra0, dec, 0.0, raS, dec + e, True) Then
                Dim oRA As Int32, oDEC As Int32, nRA As Int32, nDEC As Int32, dRA As Long, dDEC As Long, note As String = ""
                Dim curRA As Int32, curDEC As Int32
                T.StubLST = lst
                SlewCounts(ra0, dec, curRA, curDEC)
                T.ComputeSyncCounts(raS, dec + e, lst, curRA, curDEC, nRA, nDEC, dRA, dDEC, note)
                OldSyncCounts(raS, dec + e, oRA, oDEC)
                Check(Math.Abs(CLng(nRA) - oRA) <= 1 AndAlso nDEC = oDEC, hemi & " HA " & ha & ": new sync differs from the old one away from the meridian (" & nRA & "/" & oRA & ", " & nDEC & "/" & oDEC & ")")
            End If
        Next
        ' 5. near HA +-12 (RA wrap): tube at HA -11.98, solve says HA +11.99
        Scenario(hemi & ": RA wrap near HA 12", lst, Wrap24(lst + 11.98), dec, 0.0, Wrap24(lst - 11.99), dec, True)
        ' 6. near the pole
        Scenario(hemi & ": near pole, solve across meridian", lst, Wrap24(lst + 0.05), If(lat >= 0, 89.5, -89.5), 0.08, Wrap24(lst + 0.05 - m), If(lat >= 0, 89.6, -89.6), True)
        ' 7. the backstop: too far is refused, nothing written (SyncToTarget throws before ESSp0/ESSp1)
        Scenario(hemi & ": RA 1.5h away -> refused", lst, Wrap24(lst + 2), dec, 0.0, Wrap24(lst + 2 + 1.5), dec, False)
        Scenario(hemi & ": DEC 12 deg away -> refused", lst, Wrap24(lst + 2), dec, 0.0, Wrap24(lst + 2), dec + If(lat >= 0, 12, -12), False)
        Scenario(hemi & ": RA 59 min, DEC 9.9 deg -> accepted", lst, Wrap24(lst + 2), dec, 0.0, Wrap24(lst + 2 + 59 * m), dec + If(lat >= 0, 9.9, -9.9), True)
    End Sub

    Private Sub RunEq(lat As Double)
        Telescope.SiteLatitudeValue = lat
        Telescope.ScottyMount = True
        Dim lst As Double = 10.0
        Dim dec As Double = If(lat >= 0, 30.0, -30.0)
        Console.WriteLine("== ScottyMount (EQ/fork), lat " & lat)
        For Each ha As Double In {-0.02, 0.02, -3.0, 3.0}
            Dim curRA As Int32, curDEC As Int32, oRA As Int32, oDEC As Int32
            Dim nRA As Int32, nDEC As Int32, dRA As Long, dDEC As Long, note As String = ""
            Dim ra0 As Double = Wrap24(lst - ha)
            Dim raS As Double = Wrap24(ra0 + 0.05)
            T.StubLST = lst
            SlewCounts(ra0, dec, curRA, curDEC)
            Dim ok As Boolean = T.ComputeSyncCounts(raS, dec + 0.1, lst, curRA, curDEC, nRA, nDEC, dRA, dDEC, note)
            OldSyncCounts(raS, dec + 0.1, oRA, oDEC)
            Check(ok, "EQ HA " & ha & ": small sync refused")
            Check(Math.Abs(CLng(nRA) - oRA) <= 1 AndAlso nDEC = oDEC, "EQ HA " & ha & ": behaviour changed (" & nRA & "/" & oRA & ", " & nDEC & "/" & oDEC & ")")
        Next
        Dim r1 As Int32, d1 As Int32, a As Int32, b As Int32, x As Long, y As Long, n As String = ""
        T.StubLST = lst
        SlewCounts(lst, dec, r1, d1)
        Check(Not T.ComputeSyncCounts(Wrap24(lst + 2), dec, lst, r1, d1, a, b, x, y, n), "EQ: 2h sync was not refused")
        Telescope.ScottyMount = False
    End Sub

    Function Main() As Integer
        RunSite(40.0)
        RunSite(-35.0)
        RunEq(40.0)
        RunEq(-35.0)
        Console.WriteLine()
        Console.WriteLine(String.Format("{0} passed, {1} failed", Pass, Fail))
        Return If(Fail = 0, 0, 1)
    End Function
End Module
