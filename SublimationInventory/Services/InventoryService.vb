Imports MySql.Data.MySqlClient
Imports SublimationInventory.Data
Imports SublimationInventory.Models

Namespace Services
    ''' <summary>
    ''' SINGLE source of truth for computed on-hand quantities.
    ''' On-hand = SUM(In.Quantity) - SUM(Out.Quantity) per item.
    ''' Dashboard, Supplies and Reports all derive stock levels from here -
    ''' there is no separate calculation path and no stored running total.
    ''' </summary>
    Public Module InventoryService

        Public Function GetOnHandByItem() As Dictionary(Of Integer, Integer)
            Dim map As New Dictionary(Of Integer, Integer)()
            Using conn = Database.GetConnection()
                conn.Open()
                Dim sql = "SELECT ItemId, SUM(CASE WHEN `Type`='In' THEN Quantity ELSE -Quantity END) AS OnHand " &
                          "FROM StockTransactions GROUP BY ItemId"
                Using cmd As New MySqlCommand(sql, conn)
                    Using r = cmd.ExecuteReader()
                        While r.Read()
                            map(Convert.ToInt32(r("ItemId"))) = Convert.ToInt32(r("OnHand"))
                        End While
                    End Using
                End Using
            End Using
            Return map
        End Function

        Public Function GetOnHand(itemId As Integer) As Integer
            Using conn = Database.GetConnection()
                conn.Open()
                Dim sql = "SELECT IFNULL(SUM(CASE WHEN `Type`='In' THEN Quantity ELSE -Quantity END),0) " &
                          "FROM StockTransactions WHERE ItemId=@id"
                Using cmd As New MySqlCommand(sql, conn)
                    cmd.Parameters.AddWithValue("@id", itemId)
                    Return Convert.ToInt32(cmd.ExecuteScalar())
                End Using
            End Using
        End Function

        Public Function GetItemsWithStock() As List(Of ItemStock)
            Dim onHand = GetOnHandByItem()
            Dim list As New List(Of ItemStock)()
            For Each it In ItemRepository.GetAll()
                Dim qty = If(onHand.ContainsKey(it.ItemId), onHand(it.ItemId), 0)
                list.Add(New ItemStock With {.Item = it, .OnHand = qty})
            Next
            Return list
        End Function

        Public Function GetLowStockItems() As List(Of ItemStock)
            Return GetItemsWithStock().Where(Function(x) x.IsLowStock).ToList()
        End Function

        Public Function GetLowStockCount() As Integer
            Return GetLowStockItems().Count
        End Function

        ''' <summary>
        ''' True if at least one item has a reorder level configured. A zero low-stock
        ''' count means something very different when no thresholds exist at all, and the
        ''' dashboard says so rather than implying everything is healthy.
        ''' </summary>
        Public Function AnyReorderLevelSet() As Boolean
            Return ItemRepository.GetAll().Any(Function(i) i.ReorderThreshold > 0)
        End Function

        Public Function GetTotalUnitsInStock() As Integer
            Return GetItemsWithStock().Sum(Function(x) Math.Max(0, x.OnHand))
        End Function

        Public Function GetTotalInventoryValue() As Decimal
            Return GetItemsWithStock().Sum(Function(x) x.StockValue)
        End Function

        ''' <summary>
        ''' Records one or many stock-out lines as a single all-or-nothing operation.
        ''' Lines for the same item are merged. The item rows are locked and on-hand is
        ''' re-checked inside the transaction, so the batch can never drive stock
        ''' negative - even if another screen spent the same stock a moment earlier.
        ''' </summary>
        ''' <exception cref="InsufficientStockException">Nothing is written.</exception>
        Public Sub RecordStockOut(lines As IEnumerable(Of StockOutLine), occurredAt As DateTime, reason As String, notes As String)
            Dim merged = lines.Where(Function(l) l IsNot Nothing AndAlso l.Quantity > 0).
                               GroupBy(Function(l) l.ItemId).
                               Select(Function(g) New StockOutLine With {.ItemId = g.Key, .Quantity = g.Sum(Function(l) l.Quantity)}).
                               ToList()
            If merged.Count = 0 Then Throw New ArgumentException("There are no stock-out lines to record.")

            Using conn = Database.GetConnection()
                conn.Open()
                Using dbTx = conn.BeginTransaction()
                    Dim ids = merged.Select(Function(l) l.ItemId).ToList()
                    Dim inList = String.Join(",", ids.Select(Function(id, i) "@i" & i))

                    Dim names As New Dictionary(Of Integer, String)()
                    Using cmd As New MySqlCommand("SELECT ItemId, Name FROM Items WHERE ItemId IN (" & inList & ") FOR UPDATE", conn, dbTx)
                        For i = 0 To ids.Count - 1 : cmd.Parameters.AddWithValue("@i" & i, ids(i)) : Next
                        Using r = cmd.ExecuteReader()
                            While r.Read()
                                names(Convert.ToInt32(r("ItemId"))) = Convert.ToString(r("Name"))
                            End While
                        End Using
                    End Using

                    Dim onHand As New Dictionary(Of Integer, Integer)()
                    Using cmd As New MySqlCommand("SELECT ItemId, SUM(CASE WHEN `Type`='In' THEN Quantity ELSE -Quantity END) AS OnHand " &
                                                  "FROM StockTransactions WHERE ItemId IN (" & inList & ") GROUP BY ItemId", conn, dbTx)
                        For i = 0 To ids.Count - 1 : cmd.Parameters.AddWithValue("@i" & i, ids(i)) : Next
                        Using r = cmd.ExecuteReader()
                            While r.Read()
                                onHand(Convert.ToInt32(r("ItemId"))) = Convert.ToInt32(r("OnHand"))
                            End While
                        End Using
                    End Using

                    Dim problems As New List(Of String)()
                    For Each l In merged
                        If Not names.ContainsKey(l.ItemId) Then
                            problems.Add("An item in the list no longer exists.")
                            Continue For
                        End If
                        Dim available = If(onHand.ContainsKey(l.ItemId), onHand(l.ItemId), 0)
                        If l.Quantity > available Then
                            problems.Add(String.Format("{0}: requested {1}, only {2} on hand.", names(l.ItemId), l.Quantity, Math.Max(0, available)))
                        End If
                    Next
                    If problems.Count > 0 Then Throw New InsufficientStockException(problems)

                    For Each l In merged
                        TransactionRepository.Insert(New StockTransaction With {
                            .ItemId = l.ItemId, .Type = "Out", .Quantity = l.Quantity, .TransactionDate = occurredAt,
                            .Reason = reason, .Notes = notes}, conn, dbTx)
                    Next
                    dbTx.Commit()
                End Using
            End Using
        End Sub

        ''' <summary>
        ''' Records one or many stock-in lines as a single all-or-nothing operation
        ''' (lines for the same item are merged), mirroring RecordStockOut.
        ''' </summary>
        Public Sub RecordStockIn(lines As IEnumerable(Of StockOutLine), occurredAt As DateTime, source As String, notes As String)
            Dim merged = lines.Where(Function(l) l IsNot Nothing AndAlso l.Quantity > 0).
                               GroupBy(Function(l) l.ItemId).
                               Select(Function(g) New StockOutLine With {.ItemId = g.Key, .Quantity = g.Sum(Function(l) l.Quantity)}).
                               ToList()
            If merged.Count = 0 Then Throw New ArgumentException("There are no stock-in lines to record.")

            Using conn = Database.GetConnection()
                conn.Open()
                Using dbTx = conn.BeginTransaction()
                    For Each l In merged
                        TransactionRepository.Insert(New StockTransaction With {
                            .ItemId = l.ItemId, .Type = "In", .Quantity = l.Quantity, .TransactionDate = occurredAt,
                            .Source = source, .Notes = notes}, conn, dbTx)
                    Next
                    dbTx.Commit()
                End Using
            End Using
        End Sub
    End Module

    ''' <summary>Raised when a stock out asks for more than is on hand. Nothing was saved.</summary>
    Public Class InsufficientStockException
        Inherits Exception

        Public ReadOnly Property Problems As List(Of String)

        Public Sub New(problems As List(Of String))
            MyBase.New(String.Join(Environment.NewLine, problems))
            Me.Problems = problems
        End Sub
    End Class
End Namespace