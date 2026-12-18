Public Class frmRate
    Public rateid As Integer = Nothing

    Private Sub frmRate_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Connect()
        loadform()
    End Sub

    Public Sub loadform()
        rateid = Nothing
        fill()
    End Sub

    Private Sub txtsearch_TextChanged(sender As Object, e As EventArgs) Handles txtsearch.TextChanged
        fill()
    End Sub

    Public Sub fill()
        Dim search As String = txtsearch.Text.Trim()
        Dim query As String = "SELECT id, date, rate FROM tblrates"
        If search <> "" Then
            query &= " WHERE rate LIKE @s OR date LIKE @s"
        End If
        query &= " ORDER BY date DESC"

        GetQuery(query, "tblrates", P("@s", "%" & search & "%"))
        lvrate.Items.Clear()

        For Each r As DataRow In ds.Tables("tblrates").Rows
            With lvrate.Items.Add(r("id").ToString())
                .SubItems.Add(CDate(r("date")).ToShortDateString())
                .SubItems.Add(Format(CDec(r("rate")), "N2"))
            End With
        Next
    End Sub

    ' New, Update and the list's double-click all go through the same dialog:
    ' it takes the rate id -- 0 to add -- and answers with its DialogResult.
    Private Sub OpenRate(recordId As Integer)
        Using dlg As New DlgRate()
            dlg.RecordID = recordId
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                fill()
                rateid = Nothing
            End If
        End Using
    End Sub

    Private Sub btnnew_Click(sender As Object, e As EventArgs) Handles btnnew.Click
        OpenRate(0)
    End Sub

    Private Sub btnupdate_Click(sender As Object, e As EventArgs) Handles btnupdate.Click
        If rateid = Nothing Then
            MsgBox("Select a rate to update.", MsgBoxStyle.Information)
            Exit Sub
        End If
        OpenRate(rateid)
    End Sub

    Private Sub lvrate_SelectedIndexChanged(sender As Object, e As EventArgs) Handles lvrate.SelectedIndexChanged
        If lvrate.SelectedItems.Count = 0 Then
            rateid = Nothing
            Exit Sub
        End If
        rateid = CInt(lvrate.SelectedItems(0).SubItems(0).Text)
    End Sub

    Private Sub lvrate_DoubleClick(sender As Object, e As EventArgs) Handles lvrate.DoubleClick
        If lvrate.SelectedItems.Count = 0 Then Exit Sub
        OpenRate(CInt(lvrate.SelectedItems(0).SubItems(0).Text))
    End Sub

    Private Sub btndelete_Click(sender As Object, e As EventArgs) Handles btndelete.Click
        If rateid = Nothing Then
            MsgBox("Select a rate to delete.", MsgBoxStyle.Information)
            Exit Sub
        End If

        ' Bills are priced with the newest rate, so at least one must always exist.
        If CInt(GetValue("SELECT COUNT(*) FROM tblrates")) <= 1 Then
            MsgBox("This is the only rate. Add a new rate before deleting it, because bills need a rate.", MsgBoxStyle.Exclamation)
            Exit Sub
        End If

        If MsgBox("Delete this rate?", MsgBoxStyle.YesNo + MsgBoxStyle.Question) = MsgBoxResult.Yes Then
            If SetQuery("DELETE FROM tblrates WHERE id = @id", P("@id", rateid)) Then
                Toast.Notify("Rate deleted successfully!")
                rateid = Nothing
                fill()
            End If
        End If
    End Sub

    ' Window resizing. Holds the window to the size this layout was drawn
    ' for, and keeps the drawn panels in step with the anchored ones.
    Private Sub ResponsiveLoad(sender As Object, e As EventArgs) Handles MyBase.Load
        Responsive.Hold(Me)
        Responsive.Fill(Me.lvrate)
        Responsive.Follow(Me.rec, Responsive.Follows.Width Or Responsive.Follows.Height)
    End Sub
End Class
