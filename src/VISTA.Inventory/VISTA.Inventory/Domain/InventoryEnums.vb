Option Strict On
Option Explicit On
Option Compare Binary

Namespace Domain
    Public Enum RowLockMode
        None = 0
        Share = 1
        ForUpdate = 2
    End Enum

    Public Enum VelocityTier
        Dead = 0
        Slow = 1
        Moderate = 2
        Fast = 3
    End Enum

    Public Enum StockoutRiskLevel
        Ok = 0
        Warning = 1
        Critical = 2
    End Enum

    Public Enum ExpiryBucket
        Ok = 0
        NearExpiry = 1
        Expired = 2
    End Enum

    Public Enum DashboardFilterMode
        All = 0
        LowOrOut = 1
        NearExpiry = 2
        Expired = 3
        VelocityFast = 4
        VelocityModerate = 5
        VelocitySlow = 6
        VelocityDead = 7
        Critical = 8
    End Enum

    Public NotInheritable Class ShrinkageReasons
        Public Shared ReadOnly Allowed As IReadOnlyList(Of String) =
            New String() {"Damage", "Spoilage", "Admin Error"}

        Private Sub New()
        End Sub
    End Class

    Public NotInheritable Class RestockUrgency
        Public Const Critical As String = "Critical"
        Public Const High As String = "High"
        Public Const Normal As String = "Normal"

        Public Shared ReadOnly Allowed As IReadOnlyList(Of String) =
            New String() {Critical, High, Normal}

        Private Sub New()
        End Sub
    End Class

    Public NotInheritable Class RestockRequestStatus
        Public Const Open As String = "Open"
        Public Const ConvertedToPO As String = "ConvertedToPO"
        Public Const Dismissed As String = "Dismissed"
        Public Const Cancelled As String = "Cancelled"

        Private Sub New()
        End Sub
    End Class
End Namespace
