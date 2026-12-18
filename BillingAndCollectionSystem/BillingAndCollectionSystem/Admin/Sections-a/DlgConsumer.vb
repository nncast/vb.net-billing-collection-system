' Adding and editing a consumer both happen here. The caller sets RecordID --
' 0 to add, a consumer id to edit -- and reads the DialogResult: OK means the
' consumer was written, anything else means nothing was.
Public Class DlgConsumer
    ' 0 means a new consumer.
    Public Property RecordID As Integer

    Private Sub DlgConsumer_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        If RecordID > 0 Then
            Me.Text = "Edit consumer"
            lbltitle.Text = "Edit consumer"
            lblrecordid.Text = "#" & RecordID.ToString()
            LoadRecord()
        Else
            Me.Text = "New consumer"
            lbltitle.Text = "New consumer"
            lblrecordid.Text = "new"
        End If
    End Sub

    Private Sub LoadRecord()
        GetQuery("SELECT * FROM tblconsumers WHERE id = @id", "dlgconsumer", P("@id", RecordID))
        If ds.Tables("dlgconsumer").Rows.Count = 0 Then
            MsgBox("That consumer is no longer there.", MsgBoxStyle.Information)
            Me.DialogResult = DialogResult.Cancel
            Me.Close()
            Exit Sub
        End If

        Dim row As DataRow = ds.Tables("dlgconsumer").Rows(0)
        txtfname.Text = row("fname").ToString()
        txtlname.Text = row("lname").ToString()
        txtphone.Text = row("phone").ToString()
        txtaddress.Text = row("address").ToString()
    End Sub

    Private Sub btnsave_Click(sender As Object, e As EventArgs) Handles btnsave.Click
        ' The phone box is masked, so an empty one still contains its "-" literals.
        If txtfname.Text.Trim() = "" Or txtlname.Text.Trim() = "" Or Not txtphone.MaskCompleted Or txtaddress.Text.Trim() = "" Then
            MsgBox("All fields are required.", MsgBoxStyle.Critical, "Validation Error")
            Exit Sub
        End If

        Dim saved As Boolean
        If RecordID > 0 Then
            saved = SetQuery("UPDATE tblconsumers SET fname = @fname, lname = @lname, phone = @phone, address = @address WHERE id = @id",
                             P("@fname", txtfname.Text.Trim()), P("@lname", txtlname.Text.Trim()),
                             P("@phone", txtphone.Text.Trim()), P("@address", txtaddress.Text.Trim()), P("@id", RecordID))
            If saved Then Toast.Notify("Consumer updated successfully!")
        Else
            saved = SetQuery("INSERT INTO tblconsumers (fname, lname, phone, address) VALUES (@fname, @lname, @phone, @address)",
                             P("@fname", txtfname.Text.Trim()), P("@lname", txtlname.Text.Trim()),
                             P("@phone", txtphone.Text.Trim()), P("@address", txtaddress.Text.Trim()))
            If saved Then Toast.Notify("Consumer added successfully!")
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
