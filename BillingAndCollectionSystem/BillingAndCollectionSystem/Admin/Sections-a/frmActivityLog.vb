' Reads back the activity trail that BillingLogic writes. The app has no
' sign-in, so the trail says what changed and when, not who changed it.
Public Class frmActivityLog

    Public Sub loadform()
        fill()
    End Sub

    Private Sub frmActivityLog_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        fill()
    End Sub

    Public Sub fill()
        ' A database made before v0.4.0 has no trail table until something is
        ' logged, and an empty list is the honest thing to show until then.
        If Not EnsureActivityLogTable() Then
            lvactivitylog.Items.Clear()
            Return
        End If

        Dim search As String = txtsearch.Text.Trim()
        Dim query As String = "SELECT id, module, action, recordid, loggedat FROM tblactivitylog "

        If search <> "" Then
            query &= "WHERE id LIKE @s OR module LIKE @s OR action LIKE @s OR recordid LIKE @s OR loggedat LIKE @s "
        End If

        query &= "ORDER BY loggedat DESC, id DESC"

        GetQuery(query, "activity_log", P("@s", "%" & search & "%"))
        lvactivitylog.Items.Clear()

        For Each row As DataRow In ds.Tables("activity_log").Rows
            Dim item = lvactivitylog.Items.Add(row("id").ToString())
            With item.SubItems
                .Add(row("module").ToString())
                .Add(row("action").ToString())
                .Add(If(IsDBNull(row("recordid")), "N/A", "#" & row("recordid").ToString()))
                .Add(Convert.ToDateTime(row("loggedat")).ToString("yyyy-MM-dd HH:mm:ss"))
            End With
        Next
    End Sub

    Private Sub txtsearch_TextChanged(sender As Object, e As EventArgs) Handles txtsearch.TextChanged
        fill()
    End Sub

    ' Window resizing. Holds the window to the size this layout was drawn
    ' for, and keeps the drawn panels in step with the anchored ones.
    Private Sub ResponsiveLoad(sender As Object, e As EventArgs) Handles MyBase.Load
        Responsive.Hold(Me)
        Responsive.Fill(Me.lvactivitylog)
        Responsive.Follow(Me.rec, Responsive.Follows.Width Or Responsive.Follows.Height)
    End Sub
End Class
