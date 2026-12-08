Imports System.Drawing
Imports System.Windows.Forms
Imports SublimationInventory.Data
Imports SublimationInventory.Models
Imports SublimationInventory.Services
Imports SublimationInventory.UI

Namespace Forms
    Public Class ReportsControl
        Inherits UserControl

        Private gridLow, gridMove, gridValue As DataGridView
        Private cmbMoveItem, cmbMoveType As ComboBox
        Private dtMoveFrom, dtMoveTo As DateTimePicker
        Private lblGrandTotal As Label

        Private pages() As Panel
        Private tabBtns() As Button
        Private indicator As Panel

        Public Sub New()
            Me.BackColor = Theme.ContentBg
            Me.Padding = New Padding(28, 22, 28, 22)
            Build()
            LoadLowStock()
            LoadMovement()
            LoadValue()
        End Sub

        Private Sub Build()
            Dim root As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 2, .BackColor = Theme.ContentBg}
            root.RowStyles.Add(New RowStyle(SizeType.Absolute, 46))
            root.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
            Me.Controls.Add(root)

            root.Controls.Add(New Label With {.Text = "Reports", .Font = Theme.AppFont(20.0F, FontStyle.Bold),
                                              .ForeColor = Theme.TextDark, .AutoSize = True}, 0, 0)

            ' ---------- Card shell with custom underline tabs ----------
            Dim card As New RoundedPanel With {.Dock = DockStyle.Fill, .FillColor = Theme.CardBg, .BackColor = Theme.ContentBg, .Padding = New Padding(2)}
            root.Controls.Add(card, 0, 1)

            Dim strip As New Panel With {.Dock = DockStyle.Top, .Height = 50, .BackColor = Theme.CardBg}
            AddHandler strip.Paint, Sub(s, e)
                                        Using p As New Pen(Theme.BorderStrong)
                                            e.Graphics.DrawLine(p, 12, strip.Height - 1, strip.Width - 12, strip.Height - 1)
                                        End Using
                                    End Sub
            card.Controls.Add(strip)

            Dim labels = New String() {"Low Stock", "Stock Movement", "Stock Value"}
            Dim widths = New Integer() {120, 160, 130}
            tabBtns = New Button(2) {}
            Dim x = 16
            For i = 0 To 2
                tabBtns(i) = MakeTab(labels(i), x, widths(i))
                Dim idx = i
                AddHandler tabBtns(i).Click, Sub(s, e) SelectTab(idx)
                strip.Controls.Add(tabBtns(i))
                x += widths(i) + 8
            Next
            indicator = New Panel With {.Height = 3, .BackColor = Theme.Accent}
            strip.Controls.Add(indicator)
            indicator.BringToFront()

            Dim content As New Panel With {.Dock = DockStyle.Fill, .BackColor = Theme.CardBg}
            card.Controls.Add(content)
            content.BringToFront()

            Dim pageLow As New Panel With {.Dock = DockStyle.Fill, .BackColor = Theme.CardBg, .Padding = New Padding(18, 14, 18, 18)}
            Dim pageMove As New Panel With {.Dock = DockStyle.Fill, .BackColor = Theme.CardBg, .Padding = New Padding(18, 14, 18, 18)}
            Dim pageValue As New Panel With {.Dock = DockStyle.Fill, .BackColor = Theme.CardBg, .Padding = New Padding(18, 14, 18, 18)}
            pages = New Panel() {pageLow, pageMove, pageValue}
            content.Controls.AddRange(pages)

            BuildLowTab(pageLow)
            BuildMoveTab(pageMove)
            BuildValueTab(pageValue)

            SelectTab(0)
        End Sub

        ' ---------------- custom tabs ----------------
        Private Function MakeTab(text As String, x As Integer, w As Integer) As Button
            Dim b As New Button With {.Text = text, .FlatStyle = FlatStyle.Flat, .Location = New Point(x, 9),
                                      .Size = New Size(w, 34), .Font = Theme.AppFont(11.0F), .BackColor = Theme.CardBg,
                                      .ForeColor = Theme.TextMuted, .Cursor = Cursors.Hand, .TabStop = False}
            b.FlatAppearance.BorderSize = 0
            b.FlatAppearance.MouseOverBackColor = Theme.CardBg
            Return b
        End Function

        Private Sub SelectTab(idx As Integer)
            If pages Is Nothing Then Return
            For i = 0 To pages.Length - 1
                pages(i).Visible = (i = idx)
                tabBtns(i).ForeColor = If(i = idx, Theme.Accent, Theme.TextMuted)
                tabBtns(i).Font = Theme.AppFont(11.0F, If(i = idx, FontStyle.Bold, FontStyle.Regular))
            Next
            indicator.Width = tabBtns(idx).Width
            indicator.Left = tabBtns(idx).Left
            indicator.Top = tabBtns(idx).Parent.Height - 3
        End Sub

        ' ---------------- toolbar helpers ----------------
        Private Function RightBar() As FlowLayoutPanel
            Return New FlowLayoutPanel With {.Dock = DockStyle.Right, .FlowDirection = FlowDirection.LeftToRight,
                                             .AutoSize = True, .AutoSizeMode = AutoSizeMode.GrowAndShrink,
                                             .WrapContents = False, .BackColor = Color.Transparent, .Padding = New Padding(16, 6, 0, 0)}
        End Function

        Private Sub StyleField(c As Control)
            c.BackColor = Theme.CardBg
            AddHandler c.Enter, Sub() c.BackColor = Theme.Shift(Theme.Accent, 0.86F)
            AddHandler c.Leave, Sub() c.BackColor = Theme.CardBg
        End Sub

        ' ---------------- Low stock ----------------
        Private Sub BuildLowTab(page As Panel)
            ' 6px top + 38px buttons + 12px gap above the table.
            Dim bar As New Panel With {.Dock = DockStyle.Top, .Height = 56, .BackColor = Theme.CardBg}
            Dim right = RightBar()
            Dim btnPrint As New Button With {.Text = "Print Report", .Size = New Size(126, 34), .Margin = New Padding(0, 0, 10, 0)}
            UiHelpers.StyleAccentButton(btnPrint)
            AddHandler btnPrint.Click, Sub(s, e) ReportExporter.Preview(Me, gridLow, "Low Stock Report",
                                                                       "Items at or below their reorder level.")
            Dim btn As New Button With {.Text = "Export CSV", .Size = New Size(120, 34), .Margin = New Padding(0)}
            UiHelpers.StyleSecondaryButton(btn)
            AddHandler btn.Click, Sub(s, e) UiHelpers.ExportGridToCsv(gridLow, "low_stock_report.csv")
            right.Controls.Add(btnPrint)
            right.Controls.Add(btn)
            bar.Controls.Add(right)
            bar.Controls.Add(New Label With {.Text = "Items at or below their reorder threshold. Click a column header to sort.",
                                             .ForeColor = Theme.TextMuted, .AutoSize = True, .Location = New Point(2, 16), .BackColor = Color.Transparent})

            gridLow = NewGrid()
            gridLow.Columns.Add("Name", "Item Name")
            gridLow.Columns.Add("Category", "Category")
            gridLow.Columns.Add("OnHand", "On Hand")
            gridLow.Columns.Add("Reorder", "Reorder At")
            gridLow.Columns.Add("Short", "Shortfall")
            gridLow.Columns.Add("Status", "Status")
            UiHelpers.SetMinColumnWidths(gridLow, 190, 150, 90, 100, 90, 130)
            UiHelpers.AlignRight(gridLow, "OnHand", "Reorder", "Short")
            UiHelpers.SetFillWeights(gridLow, 30, 22, 12, 12, 11, 13)
            UiHelpers.UsePillColumn(gridLow, "Status")
            For Each c As DataGridViewColumn In gridLow.Columns
                c.SortMode = DataGridViewColumnSortMode.Automatic
            Next

            page.Controls.Add(WrapInCard(gridLow))
            page.Controls.Add(bar)
        End Sub

        Private Sub LoadLowStock()
            gridLow.Rows.Clear()
            ' Most urgent first: Out of Stock, then Critical, then Low.
            For Each s In InventoryService.GetLowStockItems().OrderBy(Function(x) CInt(x.Status)).ThenBy(Function(x) x.Item.Name)
                Dim idx = gridLow.Rows.Add(s.Item.Name, s.Item.Category, s.OnHand, s.Item.ReorderThreshold,
                                           Math.Max(0, s.Item.ReorderThreshold - s.OnHand), StockLevels.Label(s.Status))
                UiHelpers.SetPill(gridLow.Rows(idx), "Status", Theme.StatusPill(s.Status))
            Next
            ' A fake data row would be exported and sorted like real data - show an overlay instead.
            UiHelpers.ShowEmptyMessage(gridLow,
                If(InventoryService.AnyReorderLevelSet(),
                   "No items are low on stock.",
                   "No reorder levels set yet - set one on an item to enable low-stock alerts."))
        End Sub

        ' ---------------- Stock movement ----------------
        Private Sub BuildMoveTab(page As Panel)
            ' Outer bar: 2 columns. col0 = flexible filters (wraps), col1 = buttons (reserved, right).
            Dim bar As New TableLayoutPanel With {.Dock = DockStyle.Top, .ColumnCount = 2, .RowCount = 1,
                                          .AutoSize = True, .AutoSizeMode = AutoSizeMode.GrowAndShrink,
                                          .BackColor = Theme.CardBg, .Padding = New Padding(0, 4, 0, 6)}
            bar.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))   ' filters (shrinks -> wraps)
            bar.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))       ' buttons (always reserved)
            bar.RowStyles.Add(New RowStyle(SizeType.AutoSize))

            ' --- filters: wrapping flow; each label+field is one unit so pairs never split ---
            Dim filters As New FlowLayoutPanel With {.Dock = DockStyle.Fill, .FlowDirection = FlowDirection.LeftToRight,
                                             .WrapContents = True, .AutoSize = True,
                                             .AutoSizeMode = AutoSizeMode.GrowAndShrink, .BackColor = Color.Transparent,
                                             .Margin = New Padding(0)}

            dtMoveFrom = New DateTimePicker With {.Format = DateTimePickerFormat.Short, .Width = 104,
                                          .Margin = New Padding(0), .Value = DateTime.Now.AddMonths(-3)}
            dtMoveTo = New DateTimePicker With {.Format = DateTimePickerFormat.Short, .Width = 104,
                                        .Margin = New Padding(0), .Value = DateTime.Now}

            cmbMoveType = New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = 88, .Margin = New Padding(0)}
            cmbMoveType.Items.AddRange(New Object() {"All", "In", "Out"})
            cmbMoveType.SelectedIndex = 0
            StyleField(cmbMoveType)

            cmbMoveItem = New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = 168, .Margin = New Padding(0)}
            Dim filterList As New List(Of Item) From {New Item With {.ItemId = 0, .Name = "All items"}}
            filterList.AddRange(ItemRepository.GetAll())
            cmbMoveItem.DisplayMember = "Name" : cmbMoveItem.ValueMember = "ItemId" : cmbMoveItem.DataSource = filterList
            StyleField(cmbMoveItem)

            filters.Controls.Add(MoveField("From", dtMoveFrom))
            filters.Controls.Add(MoveField("To", dtMoveTo))
            filters.Controls.Add(MoveField("Type", cmbMoveType))
            filters.Controls.Add(MoveField("Item", cmbMoveItem))

            ' normalize all filter fields to one height + font so rows line up
            For Each f As Control In New Control() {dtMoveFrom, dtMoveTo, cmbMoveType, cmbMoveItem}
                f.Font = Theme.AppFont(10.0F)
                f.Height = 26
            Next


            ' --- buttons: own column, never overlapped ---
            Dim buttons As New FlowLayoutPanel With {.Dock = DockStyle.Fill, .FlowDirection = FlowDirection.LeftToRight,
                                             .WrapContents = False, .AutoSize = True,
                                             .AutoSizeMode = AutoSizeMode.GrowAndShrink, .BackColor = Color.Transparent,
                                             .Margin = New Padding(16, 0, 0, 0)}
            Dim btnApply As New Button With {.Text = "Apply", .Size = New Size(84, 34), .Margin = New Padding(0, 2, 10, 0)}
            UiHelpers.StyleAccentButton(btnApply)
            AddHandler btnApply.Click, Sub(s, e)
                                           If dtMoveFrom.Value.Date > dtMoveTo.Value.Date Then
                                               Toast.Notify(Me, ModalKind.Warning, "Check the dates", "The From date is after the To date.")
                                               Return
                                           End If
                                           LoadMovement()
                                       End Sub
            Dim btnPrintMove As New Button With {.Text = "Print Report", .Size = New Size(126, 34), .Margin = New Padding(0, 2, 10, 0)}
            UiHelpers.StyleAccentButton(btnPrintMove)
            AddHandler btnPrintMove.Click, Sub(s, e) ReportExporter.Preview(Me, gridMove, "Stock Movement Report", MovementSubtitle())
            Dim btnExport As New Button With {.Text = "Export CSV", .Size = New Size(116, 34), .Margin = New Padding(0, 2, 0, 0)}
            UiHelpers.StyleSecondaryButton(btnExport)
            AddHandler btnExport.Click, Sub(s, e) UiHelpers.ExportGridToCsv(gridMove, "stock_movement_report.csv")
            buttons.Controls.Add(btnApply)
            buttons.Controls.Add(btnPrintMove)
            buttons.Controls.Add(btnExport)

            bar.Controls.Add(filters, 0, 0)
            bar.Controls.Add(buttons, 1, 0)

            gridMove = NewGrid()
            gridMove.Columns.Add("Date", "Date")
            gridMove.Columns.Add("Item", "Item")
            gridMove.Columns.Add("Type", "Type")
            gridMove.Columns.Add("Qty", "Qty")
            gridMove.Columns.Add("Balance", "Running On-Hand")
            gridMove.Columns.Add("Detail", "Source / Reason")
            UiHelpers.SetMinColumnWidths(gridMove, 110, 170, 70, 70, 130, 160)
            UiHelpers.AlignRight(gridMove, "Qty", "Balance")
            UiHelpers.SetFillWeights(gridMove, 15, 24, 10, 9, 17, 25)
            gridMove.Columns("Date").DefaultCellStyle.Format = "MMM d, yyyy"

            page.Controls.Add(WrapInCard(gridMove))
            page.Controls.Add(bar)
        End Sub

        Private Function MoveField(text As String, field As Control) As Control
            Const LABEL_W As Integer = 44   '  <-- widen this to push all dropdowns further right
            Const ROW_GAP As Integer = 10   '  <-- vertical breathing space between wrapped lines

            Dim wrap As New TableLayoutPanel With {.ColumnCount = 2, .RowCount = 1, .AutoSize = True,
                                           .AutoSizeMode = AutoSizeMode.GrowAndShrink,
                                           .Margin = New Padding(0, 0, 16, ROW_GAP), .Padding = New Padding(0),
                                           .BackColor = Color.Transparent}
            wrap.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, LABEL_W))   ' fixed -> fields align across rows
            wrap.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
            wrap.RowStyles.Add(New RowStyle(SizeType.AutoSize))

            Dim lbl As New Label With {.Text = text, .ForeColor = Theme.TextMuted, .AutoSize = True,
                               .Anchor = AnchorStyles.Left, .Margin = New Padding(0),
                               .BackColor = Color.Transparent}
            field.Anchor = AnchorStyles.Left
            field.Margin = New Padding(0)

            wrap.Controls.Add(lbl, 0, 0)
            wrap.Controls.Add(field, 1, 0)
            Return wrap
        End Function

        Private Sub LoadMovement()
            gridMove.Rows.Clear()

            Dim balAfter As New Dictionary(Of Integer, Integer)()
            Dim running As New Dictionary(Of Integer, Integer)()
            Dim allAsc = TransactionRepository.Query()
            allAsc.Reverse()
            For Each t In allAsc
                Dim delta = If(t.Type = "In", t.Quantity, -t.Quantity)
                running(t.ItemId) = If(running.ContainsKey(t.ItemId), running(t.ItemId), 0) + delta
                balAfter(t.TransactionId) = running(t.ItemId)
            Next

            Dim itemId As Integer? = Nothing
            If cmbMoveItem.SelectedValue IsNot Nothing AndAlso Convert.ToInt32(cmbMoveItem.SelectedValue) > 0 Then
                itemId = Convert.ToInt32(cmbMoveItem.SelectedValue)
            End If
            Dim type As String = Nothing
            If cmbMoveType.SelectedIndex > 0 Then type = cmbMoveType.Text

            For Each t In TransactionRepository.Query(itemId:=itemId, type:=type, fromDate:=dtMoveFrom.Value, toDate:=dtMoveTo.Value)
                Dim detail = If(t.Type = "In", t.Source, t.Reason)
                Dim idx = gridMove.Rows.Add(t.TransactionDate, t.ItemName, t.Type, t.Quantity,
                                            If(balAfter.ContainsKey(t.TransactionId), balAfter(t.TransactionId), 0), detail)
                gridMove.Rows(idx).Cells("Type").Style.ForeColor = If(t.Type = "Out", Theme.DangerRed, Theme.OkGreen)
                gridMove.Rows(idx).Cells("Type").Style.Font = Theme.AppFont(10.5F, FontStyle.Bold)
            Next
            UiHelpers.ShowEmptyMessage(gridMove, "No stock movement in this date range.")
        End Sub

        ''' <summary>Describes the active filters so a printed report is self-explanatory.</summary>
        Private Function MovementSubtitle() As String
            Dim parts As New List(Of String)()
            parts.Add(dtMoveFrom.Value.ToString("dd MMM yyyy") & " to " & dtMoveTo.Value.ToString("dd MMM yyyy"))
            If cmbMoveType.SelectedIndex > 0 Then parts.Add("Type: " & cmbMoveType.Text)
            If cmbMoveItem.SelectedValue IsNot Nothing AndAlso Convert.ToInt32(cmbMoveItem.SelectedValue) > 0 Then
                parts.Add("Item: " & cmbMoveItem.Text)
            End If
            Return String.Join("   |   ", parts)
        End Function

        ' ---------------- Stock value ----------------
        Private Sub BuildValueTab(page As Panel)
            ' 6px top + 38px buttons + 12px gap above the table.
            Dim bar As New Panel With {.Dock = DockStyle.Top, .Height = 56, .BackColor = Theme.CardBg}
            Dim right = RightBar()
            Dim btnPrintVal As New Button With {.Text = "Print Report", .Size = New Size(126, 34), .Margin = New Padding(0, 0, 10, 0)}
            UiHelpers.StyleAccentButton(btnPrintVal)
            AddHandler btnPrintVal.Click, Sub(s, e) ReportExporter.Preview(Me, gridValue, "Stock Value Report",
                                                                          "On-hand quantity valued at unit cost.")
            Dim btn As New Button With {.Text = "Export CSV", .Size = New Size(120, 34), .Margin = New Padding(0)}
            UiHelpers.StyleSecondaryButton(btn)
            AddHandler btn.Click, Sub(s, e) UiHelpers.ExportGridToCsv(gridValue, "stock_value_report.csv")
            right.Controls.Add(btnPrintVal)
            right.Controls.Add(btn)
            bar.Controls.Add(right)
            bar.Controls.Add(New Label With {.Text = "On-hand quantity × unit cost per item.",
                                             .ForeColor = Theme.TextMuted, .AutoSize = True, .Location = New Point(2, 16), .BackColor = Color.Transparent})

            ' footer pill with the grand total
            Dim footer As New Panel With {.Dock = DockStyle.Bottom, .Height = 54, .BackColor = Theme.CardBg, .Padding = New Padding(0, 8, 0, 0)}
            Dim pill As New RoundedPanel With {.Dock = DockStyle.Right, .Width = 340, .FillColor = Theme.SecondaryDark, .BackColor = Theme.CardBg, .DrawBorder = False}
            lblGrandTotal = New Label With {.Dock = DockStyle.Fill, .TextAlign = ContentAlignment.MiddleCenter,
                                            .Font = Theme.AppFont(12.0F, FontStyle.Bold), .ForeColor = Theme.TextLight, .BackColor = Color.Transparent}
            pill.Controls.Add(lblGrandTotal)
            footer.Controls.Add(pill)

            gridValue = NewGrid()
            gridValue.Columns.Add("Name", "Item Name")
            gridValue.Columns.Add("OnHand", "On Hand")
            gridValue.Columns.Add("Cost", "Unit Cost")
            gridValue.Columns.Add("Value", "Stock Value")
            UiHelpers.SetMinColumnWidths(gridValue, 220, 100, 120, 130)
            UiHelpers.AlignRight(gridValue, "OnHand", "Cost", "Value")
            UiHelpers.SetFillWeights(gridValue, 44, 16, 19, 21)
            gridValue.Columns("Cost").DefaultCellStyle.Format = UiHelpers.MoneyFormat
            gridValue.Columns("Value").DefaultCellStyle.Format = UiHelpers.MoneyFormat

            page.Controls.Add(WrapInCard(gridValue))
            page.Controls.Add(footer)
            page.Controls.Add(bar)
        End Sub

        Private Sub LoadValue()
            gridValue.Rows.Clear()
            Dim total As Decimal = 0
            For Each s In InventoryService.GetItemsWithStock()
                gridValue.Rows.Add(s.Item.Name, s.OnHand, s.Item.UnitCost, s.StockValue)
                total += s.StockValue
            Next
            lblGrandTotal.Text = "Total inventory value:   " & UiHelpers.Money(total)
            UiHelpers.ShowEmptyMessage(gridValue, "No supplies recorded yet.")
        End Sub

        ' ---------------- shared grid helpers ----------------
        Private Function NewGrid() As DataGridView
            Dim g As New DataGridView With {.Dock = DockStyle.Fill}
            UiHelpers.StyleGrid(g)
            Return g
        End Function

        Private Function WrapInCard(g As DataGridView) As Control
            Dim card As New RoundedPanel With {.Dock = DockStyle.Fill, .FillColor = Theme.CardBg, .BackColor = Theme.CardBg, .Padding = New Padding(6)}
            card.Controls.Add(g)
            Return card
        End Function
    End Class
End Namespace