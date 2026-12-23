Namespace My

    Partial Friend Class MyApplication

        ' Runs before the first form is created, whichever form that is.
        Private Sub MyApplication_Startup(sender As Object, e As ApplicationServices.StartupEventArgs) Handles Me.Startup
            Ui.UseTheme()
        End Sub

    End Class

End Namespace
