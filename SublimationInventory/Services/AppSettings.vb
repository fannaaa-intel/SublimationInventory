Imports System.Globalization
Imports SublimationInventory.Data
Imports SublimationInventory.Models

Namespace Services
    ''' <summary>
    ''' Typed access to the Settings table, cached after the first read.
    ''' Every getter falls back to a sensible default, so a missing row (or a
    ''' database that predates the Settings table) never breaks a screen.
    ''' </summary>
    Public Module AppSettings

        Public Const KeyBusinessName As String = "business.name"
        Public Const KeyBusinessAddress As String = "business.address"
        Public Const KeyBusinessContact As String = "business.contact"
        Public Const KeyCriticalPercent As String = "stock.criticalPercent"
        Public Const KeyHighMultiplier As String = "stock.highMultiplier"
        Public Const KeyLastBackup As String = "backup.last"

        Public Const DefaultBusinessName As String = "RJA Sportswear"
        Public Const DefaultCriticalPercent As Integer = 50
        Public Const DefaultHighMultiplier As Decimal = 3D

        Private _cache As Dictionary(Of String, String)

        Private Function Values() As Dictionary(Of String, String)
            If _cache Is Nothing Then
                Try
                    _cache = SettingsRepository.GetAll()
                Catch
                    ' Unreachable DB: run on defaults rather than fail every screen.
                    _cache = New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
                End Try
            End If
            Return _cache
        End Function

        ''' <summary>Drops the cache so the next read comes from the database.</summary>
        Public Sub Reload()
            _cache = Nothing
        End Sub

        Public Function GetText(key As String, fallback As String) As String
            Dim v As String = Nothing
            If Values().TryGetValue(key, v) AndAlso Not String.IsNullOrWhiteSpace(v) Then Return v
            Return fallback
        End Function

        Public Sub SetText(key As String, value As String)
            SettingsRepository.SetValue(key, value)
            Values()(key) = If(value, "")
        End Sub

        Public ReadOnly Property BusinessName As String
            Get
                Return GetText(KeyBusinessName, DefaultBusinessName)
            End Get
        End Property

        Public ReadOnly Property BusinessAddress As String
            Get
                Return GetText(KeyBusinessAddress, "")
            End Get
        End Property

        Public ReadOnly Property BusinessContact As String
            Get
                Return GetText(KeyBusinessContact, "")
            End Get
        End Property

        ''' <summary>Stock at or below this percentage of the reorder level is Critical (10-90).</summary>
        Public Property CriticalPercent As Integer
            Get
                Dim n As Integer
                If Integer.TryParse(GetText(KeyCriticalPercent, ""), n) AndAlso n >= 10 AndAlso n <= 90 Then Return n
                Return DefaultCriticalPercent
            End Get
            Set(value As Integer)
                SetText(KeyCriticalPercent, Math.Max(10, Math.Min(90, value)).ToString(CultureInfo.InvariantCulture))
            End Set
        End Property

        ''' <summary>Stock above this multiple of the reorder level is High (1.5-10).</summary>
        Public Property HighMultiplier As Decimal
            Get
                Dim d As Decimal
                If Decimal.TryParse(GetText(KeyHighMultiplier, ""), NumberStyles.Number, CultureInfo.InvariantCulture, d) AndAlso
                   d >= 1.5D AndAlso d <= 10D Then Return d
                Return DefaultHighMultiplier
            End Get
            Set(value As Decimal)
                SetText(KeyHighMultiplier, Math.Max(1.5D, Math.Min(10D, value)).ToString(CultureInfo.InvariantCulture))
            End Set
        End Property
    End Module

    ''' <summary>Grades an on-hand quantity into a specific stock level.</summary>
    Public Module StockLevels

        Public Function Classify(onHand As Integer, reorderLevel As Integer) As StockStatus
            Return Classify(onHand, reorderLevel, AppSettings.CriticalPercent, AppSettings.HighMultiplier)
        End Function

        ''' <summary>
        ''' Out of Stock: nothing on hand.
        ''' Critical: at or below CriticalPercent of the reorder level.
        ''' Low: at or below the reorder level.
        ''' High: above HighMultiplier x the reorder level (overstocked).
        ''' Normal: everything in between.
        ''' Items without a reorder level can only be Out of Stock or NoLevel.
        ''' </summary>
        Public Function Classify(onHand As Integer, reorderLevel As Integer,
                                 criticalPercent As Integer, highMultiplier As Decimal) As StockStatus
            If onHand <= 0 Then Return StockStatus.OutOfStock
            If reorderLevel <= 0 Then Return StockStatus.NoLevel
            If onHand <= CriticalLimit(reorderLevel, criticalPercent) Then Return StockStatus.Critical
            If onHand <= reorderLevel Then Return StockStatus.Low
            If onHand > HighLimit(reorderLevel, highMultiplier) Then Return StockStatus.High
            Return StockStatus.Normal
        End Function

        ''' <summary>Largest quantity that still counts as Critical.</summary>
        Public Function CriticalLimit(reorderLevel As Integer, criticalPercent As Integer) As Integer
            Return CInt(Math.Floor(reorderLevel * criticalPercent / 100.0))
        End Function

        ''' <summary>Quantity above which stock counts as High.</summary>
        Public Function HighLimit(reorderLevel As Integer, highMultiplier As Decimal) As Integer
            Return CInt(Math.Floor(reorderLevel * highMultiplier))
        End Function

        Public Function Label(s As StockStatus) As String
            Select Case s
                Case StockStatus.OutOfStock : Return "Out of Stock"
                Case StockStatus.Critical : Return "Critical"
                Case StockStatus.Low : Return "Low Stock"
                Case StockStatus.High : Return "High Stock"
                Case StockStatus.NoLevel : Return "In Stock"
                Case Else : Return "Normal"
            End Select
        End Function

        ''' <summary>Needs restocking: Out of Stock, Critical or Low.</summary>
        Public Function NeedsReorder(s As StockStatus) As Boolean
            Return s = StockStatus.OutOfStock OrElse s = StockStatus.Critical OrElse s = StockStatus.Low
        End Function
    End Module
End Namespace
