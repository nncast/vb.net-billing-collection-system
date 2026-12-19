Imports System.Drawing
Imports System.Reflection
Imports System.Windows.Forms

' The app's own logo in every title bar and on the taskbar.
'
' Windows Forms gives each new window its own default icon, so setting one
' window is not enough and the designer of every window would have to carry a
' copy. Instead the icon is hooked once at startup: whenever the app goes idle
' -- which includes inside a dialog's own message loop -- any window that is
' not already wearing it gets it.
Module AppIcon
    Private ReadOnly resourceName As String = "BillingAndCollectionSystem.billing.ico"
    Private appIcon As Icon
    Private hooked As Boolean

    Public Sub Hook()
        If hooked Then Exit Sub
        hooked = True
        AddHandler Application.Idle, AddressOf DressWindows
        DressWindows(Nothing, EventArgs.Empty)
    End Sub

    Public ReadOnly Property Current As Icon
        Get
            If appIcon Is Nothing Then
                Using stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName)
                    If stream IsNot Nothing Then appIcon = New Icon(stream)
                End Using
            End If
            Return appIcon
        End Get
    End Property

    ' Put the app's icon on one window. A window with the FixedDialog border
    ' shows no icon at all, which is what Windows does for dialogs, so this
    ' only ever shows on the real windows.
    Public Sub Apply(window As Form)
        Dim ico As Icon = Current
        If window IsNot Nothing AndAlso ico IsNot Nothing AndAlso window.Icon IsNot ico Then window.Icon = ico
    End Sub

    Private Sub DressWindows(sender As Object, e As EventArgs)
        Dim ico As Icon = Current
        If ico Is Nothing Then Exit Sub
        For Each f As Form In Application.OpenForms
            If f.Icon IsNot ico Then f.Icon = ico
        Next
    End Sub
End Module
