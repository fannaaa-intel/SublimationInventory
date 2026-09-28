Namespace Models
    ''' <summary>
    ''' How an item's on-hand quantity compares with its reorder level.
    ''' The numeric order is severity - most urgent first - so sorting by it
    ''' puts the items that need attention at the top.
    ''' </summary>
    Public Enum StockStatus
        OutOfStock = 0
        Critical = 1
        Low = 2
        Normal = 3
        High = 4
        ''' <summary>In stock, but no reorder level is set so it cannot be graded.</summary>
        NoLevel = 5
    End Enum

    ''' <summary>One day of the dashboard movement chart, split by direction.</summary>
    Public Class MovementDay
        Public Property Day As DateTime
        Public Property InQty As Integer
        Public Property OutQty As Integer
    End Class

    ''' <summary>One line of a stock-out request (individual or multiple).</summary>
    Public Class StockOutLine
        Public Property ItemId As Integer
        Public Property Quantity As Integer
    End Class
End Namespace
