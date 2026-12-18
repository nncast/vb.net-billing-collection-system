' Adding and editing a rate both happen here. The caller sets RecordID -- 0 to
' add, a rate id to edit -- and reads the DialogResult: OK means the rate was
' written, anything else means nothing was.
Public Class DlgRate
    ' 0 means a new rate.
    Public Property RecordID As Integer

    Private Sub DlgRate_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        If RecordID > 0 Then
            Me.Text = "Edit rate"
            lbltitle.Text = "Edit rate"
            lblrecordid.Text = "#" & RecordID.ToString()
            LoadRecord()
        Else
            Me.Text = "New rate"
            lbltitle.Text = "New rate"
            lblrecordid.Text = "new"
        End If
    End Sub

    Private Sub LoadRecord()
        GetQuery("SELECT rate FROM tblrates WHERE id = @id", "dlgrate", P("@id", RecordID))
        If ds.Tables("dlgrate").Rows.Count = 0 Then
            MsgBox("That rate is no longer there.", MsgBoxStyle.Information)
            Me.DialogResult = DialogResult.Cancel
            Me.Close()
            Exit Sub
        End If
        txtrate.Text = Format(CDec(ds.Tables("dlgrate").Rows(0)("rate")), "N2")
    End Sub

    Private Sub btnsave_Click(sender As Object, e As EventArgs) Handles btnsave.Click
        Dim rate As Decimal
        If txtrate.Text.Trim() = "" Then
            MsgBox("Rate is required!", MsgBoxStyle.Critical)
            Exit Sub
        End If
        If Not Decimal.TryParse(txtrate.Text.Trim(), rate) OrElse rate <= 0 Then
            MsgBox("Rate must be a number greater than zero.", MsgBoxStyle.Critical)
            Exit Sub
        End If

        Dim saved As Boolean
        If RecordID > 0 Then
            saved = SetQuery("UPDATE tblrates SET rate = @rate WHERE id = @id", P("@rate", rate), P("@id", RecordID))
            If saved Then Toast.Notify("Rate updated successfully!")
        Else
            saved = SetQuery("INSERT INTO tblrates (date, rate) VALUES (NOW(), @rate)", P("@rate", rate))
            If saved Then Toast.Notify("Rate added successfully!")
        End If
        If Not saved Then Exit Sub

        Me.DialogResult = DialogResult.OK
        Me.Close()
    End Sub

    Private Sub btncancel_Click(sender As Object, e As EventArgs) Handles btncancel.Click
        Me.DialogResult = DialogResult.Cancel
        Me.Close()
    End Sub
End Class
