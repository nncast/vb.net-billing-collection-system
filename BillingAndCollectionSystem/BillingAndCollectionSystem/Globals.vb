Imports Microsoft.VisualBasic.PowerPacks
Imports MySql.Data.MySqlClient

Module Globals
    Public shapeList As New List(Of RectangleShape)
    Public lblList As New List(Of Control)
    Public activeStateList As New List(Of Boolean)

    Public picActiveList As New List(Of PictureBox)
    Public picNotList As New List(Of PictureBox)

    Public Sub InitializeLists()
        shapeList.Clear()
        lblList.Clear()
        activeStateList.Clear()

        shapeList.Add(frmDashboard.shapedash)
        shapeList.Add(frmDashboard.shapeconsumer)
        shapeList.Add(frmDashboard.shapereadings)
        shapeList.Add(frmDashboard.shapebills)
        shapeList.Add(frmDashboard.shapepayment)
        shapeList.Add(frmDashboard.shapereports)

        lblList.Add(frmDashboard.lbldashboard)
        lblList.Add(frmDashboard.lblconsumer)
        lblList.Add(frmDashboard.lblreadings)
        lblList.Add(frmDashboard.lblbills)
        lblList.Add(frmDashboard.lblpayment)
        lblList.Add(frmDashboard.lblreport)

        For i As Integer = 0 To shapeList.Count - 1
            activeStateList.Add(False)
        Next
    End Sub

    Public Sub InitializeImageLists()
        picActiveList = New List(Of PictureBox) From {
            frmDashboard.picdashactive, frmDashboard.picconsactive, frmDashboard.picreadactive,
            frmDashboard.picbillactive, frmDashboard.picpaymentactive, frmDashboard.picreportactive
        }

        picNotList = New List(Of PictureBox) From {
            frmDashboard.picdashnot, frmDashboard.picconsnot, frmDashboard.picreadnot,
            frmDashboard.picbillnot, frmDashboard.picpaymentnot, frmDashboard.picreportnot
        }

        lblList.Add(frmDashboard.lblrate)
        activeStateList.Add(False)

        lblList.Add(frmDashboard.lbllog)
        activeStateList.Add(False)

    End Sub

    Public Sub SetActive(indexToActivate As Integer)
        For i As Integer = 0 To activeStateList.Count - 1
            activeStateList(i) = (i = indexToActivate)

            lblList(i).ForeColor = If(i = indexToActivate, Color.FromArgb(232, 228, 227), Color.FromArgb(48, 48, 48))
            lblList(i).BackColor = If(i = indexToActivate, Color.FromArgb(48, 48, 48), Color.FromArgb(232, 228, 227))

            If i < shapeList.Count Then
                shapeList(i).FillColor = If(i = indexToActivate, Color.FromArgb(48, 48, 48), Color.FromArgb(232, 228, 227))
                shapeList(i).BorderColor = If(i = indexToActivate, Color.Orange, Color.FromArgb(48, 48, 48))
                shapeList(i).BorderWidth = If(i = indexToActivate, 2, 1)
            End If
        Next

        For i As Integer = 0 To picActiveList.Count - 1
            If i < picActiveList.Count Then
                picActiveList(i).Visible = (i = indexToActivate)
                picNotList(i).Visible = (i <> indexToActivate)
            End If
        Next
    End Sub


    ' Writes one line to the activity trail: which screen did what, and to which
    ' record. The app has no sign-in, so there is no user to record against it.
    ' The trail answers what changed and when, not who changed it.
    '
    ' Inside a transaction it goes through Execute, so it is rolled back with the
    ' work it describes; outside one it goes through SetQuery. A trail that
    ' cannot be written must not take the operation down with it, so a failure
    ' here is swallowed.
    Public Sub LogActivity(moduleName As String, action As String, recordId As Integer)
        If Not EnsureActivityLogTable() Then Return

        Const sql As String = "INSERT INTO tblactivitylog (module, action, recordid) VALUES (@m, @a, @r)"
        Dim args As MySqlParameter() = {P("@m", Truncate(moduleName, 100)), P("@a", Truncate(action, 50)), P("@r", recordId)}

        Try
            If InTransaction() Then
                Execute(sql, args)
            Else
                SetQuery(sql, args)
            End If
        Catch
            ' A trail nobody can write is not worth failing a bill over.
        End Try
    End Sub

    Public Function Truncate(text As String, maxLength As Integer) As String
        If text Is Nothing Then Return ""
        If text.Length <= maxLength Then Return text
        Return text.Substring(0, maxLength)
    End Function

    ' The activity trail arrived in v0.4.0. A database created from an earlier
    ' script gets the table the first time something is logged.
    Private activityLogReady As Boolean = False
    Public Function EnsureActivityLogTable() As Boolean
        If activityLogReady Then Return True

        Dim exists As Integer = CInt(GetValue("SELECT COUNT(*) FROM information_schema.tables " &
                                              "WHERE table_schema = DATABASE() AND table_name = 'tblactivitylog'"))
        If exists = 0 Then
            If Not SetQuery("CREATE TABLE tblactivitylog (" &
                            "id INT AUTO_INCREMENT PRIMARY KEY, " &
                            "module VARCHAR(100) NOT NULL, " &
                            "action VARCHAR(50) NOT NULL, " &
                            "recordid INT NULL, " &
                            "loggedat TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP" &
                            ") ENGINE=InnoDB") Then Return False
        End If

        activityLogReady = True
        Return True
    End Function
End Module
