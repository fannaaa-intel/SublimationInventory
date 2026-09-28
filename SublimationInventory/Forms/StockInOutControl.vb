Imports System.Drawing
Imports System.Windows.Forms
Imports SublimationInventory.Data
Imports SublimationInventory.Models
Imports SublimationInventory.Services
Imports SublimationInventory.UI

Namespace Forms
    ''' <summary>
    ''' Stock In, Stock Out (one item) and Stock Out (many items in one go).
    ''' Problems are shown on the field itself (red outline + message) rather than
    ''' in a message box, every stock out is reviewed before it is saved, and a
    ''' non-blocking toast confirms what was recorded.
    ''' </summary>
    Public Class StockInOutControl
        Inherits UserControl

        Private cmbInItem, cmbOutItem, cmbMultiItem, cmbFilterItem, cmbOutReason, cmbMultiReason As ComboBox
        Private numInQty, numOutQty, numMultiQty As NumericUpDown
        Private dtInDate, dtOutDate, dtMultiDate, dtFrom, dtTo As DateTimePicker
        Private txtInSource, txtInNotes, txtOutNotes, txtMultiNotes As TextBox
        Private lblInHint, lblOutHint, lblMultiHint, lblInPreview, lblOutPreview, lblMultiTotal, lblListTitle As Label
        Private grid, gridLines As DataGridView
        Private btnMultiRecord As Button

        Private pages() As Panel
        Private tabBtns() As Button
        Private indicator As Panel

        Private ReadOnly validator As New InlineValidator()
        Private _items As New Dictionary(Of Integer, Item)()
        Private _onHand As New Dictionary(Of Integer, Integer)()
        ''' <summary>Pending lines on the Multiple tab, in the order they were added.</summary>
        Private ReadOnly _lines As New List(Of StockOutLine)()

        ''' <summary>Test hook: when set, replaces the review dialog (returns True to confirm).</summary>
        Friend Shared ReviewOverride As Func(Of StockOutReviewDialog, Boolean)

        Private Shared ReadOnly Reasons As Object() = {"Used in order", "Damaged", "Sample", "Adjustment", "Returned to supplier", "Other"}

        Public Sub New()
            Me.BackColor = Theme.ContentBg
            Me.Padding = New Padding(28, 22, 28, 22)
            Build()
            LoadItemsIntoCombos()
            LoadHistory()
        End Sub

        Private Sub Build()
            Dim root As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 4, .BackColor = Theme.ContentBg}
            root.RowStyles.Add(New RowStyle(SizeType.Absolute, 46))
            root.RowStyles.Add(New RowStyle(SizeType.Absolute, 318))
            root.RowStyles.Add(New RowStyle(SizeType.Absolute, 70))
            root.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
            Me.Controls.Add(root)

            root.Controls.Add(New Label With {.Text = "Stock In / Out", .Font = Theme.AppFont(20.0F, FontStyle.Bold),
                                              .ForeColor = Theme.TextDark, .AutoSize = True}, 0, 0)

            ' ---------- Entry card with underline-style tabs ----------
            Dim card As New RoundedPanel With {.Dock = DockStyle.Fill, .FillColor = Theme.CardBg, .BackColor = Theme.ContentBg, .Padding = New Padding(2)}
            root.Controls.Add(card, 0, 1)

            Dim strip As New Panel With {.Dock = DockStyle.Top, .Height = 50, .BackColor = Theme.CardBg}
            AddHandler strip.Paint, Sub(s, e)
                                        Using p As New Pen(Theme.BorderStrong)
                                            e.Graphics.DrawLine(p, 12, strip.Height - 1, strip.Width - 12, strip.Height - 1)
                                        End Using
                                    End Sub
            card.Controls.Add(strip)

            Dim labels = {"Stock In", "Stock Out - Individual", "Stock Out - Multiple"}
            Dim widths = {118, 206, 200}
            tabBtns = New Button(2) {}
            Dim x = 16
            For i = 0 To 2
                tabBtns(i) = MakeTab(labels(i), x, widths(i))
                Dim idx = i
                AddHandler tabBtns(i).Click, Sub(s, e) SelectTab(idx)
                strip.Controls.Add(tabBtns(i))
                x += widths(i) + 6
            Next
            indicator = New Panel With {.Height = 3, .BackColor = Theme.Accent}
            strip.Controls.Add(indicator)
            indicator.BringToFront()

            Dim content As New Panel With {.Dock = DockStyle.Fill, .BackColor = Theme.CardBg}
            card.Controls.Add(content)
            content.BringToFront()

            pages = New Panel() {NewPage(), NewPage(), NewPage()}
            content.Controls.AddRange(pages)
            BuildInTab(pages(0))
            BuildOutTab(pages(1))
            BuildMultiTab(pages(2))

            ' ---------- Filter card ----------
            root.Controls.Add(BuildFilterBar(), 0, 2)

            ' ---------- History grid card ----------
            Dim gridCard As New RoundedPanel With {.Dock = DockStyle.Fill, .FillColor = Theme.CardBg, .BackColor = Theme.ContentBg, .Padding = New Padding(10)}
            grid = New DataGridView With {.Dock = DockStyle.Fill}
            UiHelpers.StyleGrid(grid)
            grid.Columns.Add("Date", "Date")
            grid.Columns.Add("Item", "Item")
            grid.Columns.Add("Type", "Type")
            grid.Columns.Add("Qty", "Qty")
            grid.Columns.Add("Detail", "Source / Reason")
            grid.Columns.Add("Notes", "Notes")
            grid.Columns("Date").DefaultCellStyle.Format = "MMM d, yyyy  h:mm tt"
            UiHelpers.SetMinColumnWidths(grid, 170, 170, 110, 70, 150, 160)
            UiHelpers.AlignRight(grid, "Qty")
            UiHelpers.SetFillWeights(grid, 18, 23, 12, 8, 19, 20)
            UiHelpers.UsePillColumn(grid, "Type")
            For Each c As DataGridViewColumn In grid.Columns
                c.SortMode = DataGridViewColumnSortMode.Automatic
            Next
            gridCard.Controls.Add(grid)
            root.Controls.Add(gridCard, 0, 3)

            SelectTab(0)
        End Sub

        Private Function NewPage() As Panel
            Return New Panel With {.Dock = DockStyle.Fill, .BackColor = Theme.CardBg}
        End Function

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
            validator.ClearAll()
            For i = 0 To pages.Length - 1
                pages(i).Visible = (i = idx)
                tabBtns(i).ForeColor = If(i = idx, Theme.Accent, Theme.TextMuted)
                tabBtns(i).Font = Theme.AppFont(11.0F, If(i = idx, FontStyle.Bold, FontStyle.Regular))
            Next
            indicator.Width = tabBtns(idx).Width
            indicator.Left = tabBtns(idx).Left
            indicator.Top = tabBtns(idx).Parent.Height - 3
        End Sub

        ' ================= Stock In =================
        Private Sub BuildInTab(p As Panel)
            cmbInItem = FieldCombo(p, "ITEM", 22, 16, 316)
            lblInHint = HintLabel(p, cmbInItem)
            numInQty = FieldNumeric(p, "QUANTITY", 360, 16, 160)
            dtInDate = FieldDate(p, "DATE", 542, 16)
            txtInSource = FieldText(p, "SOURCE / SUPPLIER (OPTIONAL)", 22, 86, 316, 200)
            txtInNotes = FieldText(p, "NOTES (OPTIONAL)", 360, 86, 364, 500)
            Dim btn As New Button With {.Text = "Record Stock In", .Location = New Point(22, 168), .Width = 210, .Height = 40}
            UiHelpers.StyleAccentButton(btn)
            AddHandler btn.Click, AddressOf OnRecordIn
            p.Controls.Add(btn)
            lblInPreview = PreviewLabel(p, 250, 178)
            AddHandler cmbInItem.SelectedIndexChanged, Sub() UpdateInPreview()
            AddHandler numInQty.ValueChanged, Sub() UpdateInPreview()
        End Sub

        Private Sub UpdateInPreview()
            Dim it = SelectedItem(cmbInItem)
            UpdateItemHint(lblInHint, cmbInItem)
            If it Is Nothing Then lblInPreview.Text = "" : Return
            Dim have = OnHandOf(it.ItemId)
            Dim after = have + CInt(numInQty.Value)
            Dim st = StockLevels.Classify(after, it.ReorderThreshold)
            lblInPreview.ForeColor = Theme.TextMuted
            lblInPreview.Text = String.Format("{0:N0} {2} on hand  ->  {1:N0} {2} after this entry  ({3})", have, after, UnitOf(it), StockLevels.Label(st))
        End Sub

        Private Sub OnRecordIn(sender As Object, e As EventArgs)
            validator.ClearAll()
            Dim it = SelectedItem(cmbInItem)
            If it Is Nothing Then validator.SetError(cmbInItem, "Select the item you received.")
            If numInQty.Value <= 0 Then validator.SetError(numInQty, "Enter a quantity of at least 1.")
            If validator.HasErrors Then
                validator.FocusFirst()
                Return
            End If

            Dim qty = CInt(numInQty.Value)
            TransactionRepository.Insert(New StockTransaction With {
                .ItemId = it.ItemId, .Type = "In", .Quantity = qty, .TransactionDate = Stamp(dtInDate.Value),
                .Source = txtInSource.Text.Trim(), .Notes = txtInNotes.Text.Trim()})
            RefreshStock()
            Toast.Notify(Me, ModalKind.Success, "Stock in recorded",
                         String.Format("{0:N0} {1} of {2} added. New balance: {3:N0} {1}.", qty, UnitOf(it), it.Name, OnHandOf(it.ItemId)))
            txtInSource.Clear() : txtInNotes.Clear() : numInQty.Value = 1
            UpdateInPreview()
            LoadHistory()
        End Sub

        ' ================= Stock Out - Individual =================
        Private Sub BuildOutTab(p As Panel)
            cmbOutItem = FieldCombo(p, "ITEM", 22, 16, 316)
            lblOutHint = HintLabel(p, cmbOutItem)
            numOutQty = FieldNumeric(p, "QUANTITY", 360, 16, 160)
            dtOutDate = FieldDate(p, "DATE", 542, 16)
            cmbOutReason = FieldReason(p, 22, 86, 316)
            txtOutNotes = FieldText(p, "NOTES (OPTIONAL)", 360, 86, 364, 500)
            Dim btn As New Button With {.Text = "Review Stock Out", .Location = New Point(22, 168), .Width = 210, .Height = 40}
            UiHelpers.StyleAccentButton(btn)
            AddHandler btn.Click, AddressOf OnRecordOut
            p.Controls.Add(btn)
            lblOutPreview = PreviewLabel(p, 250, 178)
            AddHandler cmbOutItem.SelectedIndexChanged, Sub() UpdateOutPreview()
            AddHandler numOutQty.ValueChanged, Sub() UpdateOutPreview()
        End Sub

        Private Sub UpdateOutPreview()
            Dim it = SelectedItem(cmbOutItem)
            UpdateItemHint(lblOutHint, cmbOutItem)
            If it Is Nothing Then lblOutPreview.Text = "" : Return
            Dim have = OnHandOf(it.ItemId)
            Dim qty = CInt(numOutQty.Value)
            If have <= 0 Then
                lblOutPreview.ForeColor = Theme.DangerRed
                lblOutPreview.Text = "This item is out of stock - record a stock in first."
            ElseIf qty > have Then
                lblOutPreview.ForeColor = Theme.DangerRed
                lblOutPreview.Text = String.Format("Only {0:N0} {1} available - reduce the quantity.", have, UnitOf(it))
            Else
                Dim st = StockLevels.Classify(have - qty, it.ReorderThreshold)
                lblOutPreview.ForeColor = If(StockLevels.NeedsReorder(st), Theme.LowStockText, Theme.TextMuted)
                lblOutPreview.Text = String.Format("{0:N0} {2} on hand  ->  {1:N0} {2} after  ({3})", have, have - qty, UnitOf(it), StockLevels.Label(st))
            End If
        End Sub

        Private Sub OnRecordOut(sender As Object, e As EventArgs)
            validator.ClearAll()
            RefreshStock()   ' validate against the latest figures, not the ones loaded with the screen
            Dim it = SelectedItem(cmbOutItem)
            Dim qty = CInt(numOutQty.Value)
            If it Is Nothing Then
                validator.SetError(cmbOutItem, "Select the item to take out.")
            ElseIf OnHandOf(it.ItemId) <= 0 Then
                validator.SetError(cmbOutItem, "This item is out of stock.")
            ElseIf qty > OnHandOf(it.ItemId) Then
                validator.SetError(numOutQty, String.Format("Only {0:N0} available.", OnHandOf(it.ItemId)))
            End If
            If qty <= 0 Then validator.SetError(numOutQty, "Enter a quantity of at least 1.")
            If cmbOutReason.Text.Trim() = "" Then validator.SetError(cmbOutReason, "Choose or type a reason.")
            If validator.HasErrors Then
                validator.FocusFirst()
                UpdateOutPreview()
                Return
            End If

            Dim lines = New List(Of StockOutLine) From {New StockOutLine With {.ItemId = it.ItemId, .Quantity = qty}}
            If CommitStockOut(lines, dtOutDate.Value, cmbOutReason.Text.Trim(), txtOutNotes.Text.Trim()) Then
                txtOutNotes.Clear() : numOutQty.Value = 1
                UpdateOutPreview()
            End If
        End Sub

        ' ================= Stock Out - Multiple =================
        Private Sub BuildMultiTab(p As Panel)
            cmbMultiItem = FieldCombo(p, "ITEM", 22, 16, 250)
            lblMultiHint = HintLabel(p, cmbMultiItem)
            numMultiQty = FieldNumeric(p, "QUANTITY", 286, 16, 84)
            Dim btnAdd As New Button With {.Text = "+ Add", .Location = New Point(382, 37), .Size = New Size(76, 32)}
            UiHelpers.StyleNavyButton(btnAdd)
            btnAdd.Height = 32
            AddHandler btnAdd.Click, AddressOf OnAddLine
            p.Controls.Add(btnAdd)

            dtMultiDate = FieldDate(p, "DATE", 22, 86)
            dtMultiDate.Width = 140
            cmbMultiReason = FieldReason(p, 176, 86, 282)
            txtMultiNotes = FieldText(p, "NOTES (OPTIONAL)", 22, 156, 436, 500)
            p.Controls.Add(New Label With {.Text = "Add each item with its quantity, then review and record them all at once.",
                                           .Font = Theme.AppFont(9.0F), .ForeColor = Theme.TextMuted, .AutoSize = True,
                                           .Location = New Point(22, 226), .BackColor = Color.Transparent})
            AddHandler cmbMultiItem.SelectedIndexChanged, Sub() UpdateItemHint(lblMultiHint, cmbMultiItem)

            ' ---- right side: the pending list ----
            Const ListX As Integer = 486
            lblListTitle = New Label With {.Text = "ITEMS TO STOCK OUT (0)", .AutoSize = True, .ForeColor = Theme.TextMuted,
                                           .Font = Theme.AppFont(8.5F, FontStyle.Bold), .Location = New Point(ListX, 16), .BackColor = Color.Transparent}
            p.Controls.Add(lblListTitle)

            gridLines = New DataGridView With {.Location = New Point(ListX, 38), .Size = New Size(Math.Max(200, p.Width - ListX - 18), 170),
                                               .Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right}
            UiHelpers.StyleGrid(gridLines)
            gridLines.ColumnHeadersHeight = 34
            gridLines.RowTemplate.Height = 32
            gridLines.ColumnHeadersDefaultCellStyle.Font = Theme.AppFont(9.5F, FontStyle.Bold)
            gridLines.DefaultCellStyle.Font = Theme.AppFont(10.0F)
            gridLines.Columns.Add("Item", "Item")
            gridLines.Columns.Add("OnHand", "On Hand")
            gridLines.Columns.Add("Qty", "Qty")
            gridLines.Columns.Add("After", "After")
            Dim rm As New DataGridViewButtonColumn With {.Name = "Remove", .HeaderText = "", .Text = "Remove",
                                                         .UseColumnTextForButtonValue = True, .FlatStyle = FlatStyle.Flat}
            rm.DefaultCellStyle.ForeColor = Theme.DangerRed
            rm.DefaultCellStyle.SelectionForeColor = Theme.DangerRed
            gridLines.Columns.Add(rm)
            UiHelpers.SetMinColumnWidths(gridLines, 120, 88, 56, 64, 76)
            UiHelpers.SetFillWeights(gridLines, 42, 16, 12, 13, 17)
            UiHelpers.AlignRight(gridLines, "OnHand", "Qty", "After")
            For Each c As DataGridViewColumn In gridLines.Columns
                c.SortMode = DataGridViewColumnSortMode.NotSortable
            Next
            AddHandler gridLines.CellContentClick, Sub(s, e)
                                                       If e.RowIndex >= 0 AndAlso gridLines.Columns(e.ColumnIndex).Name = "Remove" Then
                                                           _lines.RemoveAt(e.RowIndex)
                                                           RefreshLines()
                                                       End If
                                                   End Sub
            UiHelpers.ShowEmptyMessage(gridLines, "No items yet - pick an item and quantity, then click + Add.")
            p.Controls.Add(gridLines)
            AddHandler p.Resize, Sub() gridLines.Width = Math.Max(200, p.Width - ListX - 18)

            lblMultiTotal = New Label With {.AutoSize = True, .ForeColor = Theme.TextDark, .Font = Theme.AppFont(10.0F, FontStyle.Bold),
                                            .Location = New Point(ListX, 224), .BackColor = Color.Transparent}
            p.Controls.Add(lblMultiTotal)

            btnMultiRecord = New Button With {.Text = "Review Stock Out", .Size = New Size(180, 38),
                                              .Anchor = AnchorStyles.Top Or AnchorStyles.Right}
            UiHelpers.StyleAccentButton(btnMultiRecord)
            AddHandler btnMultiRecord.Click, AddressOf OnRecordMultiple
            Dim btnClear As New Button With {.Text = "Clear List", .Size = New Size(104, 38), .Anchor = AnchorStyles.Top Or AnchorStyles.Right}
            UiHelpers.StyleSecondaryButton(btnClear)
            AddHandler btnClear.Click, Sub()
                                           If _lines.Count = 0 Then Return
                                           _lines.Clear()
                                           RefreshLines()
                                       End Sub
            p.Controls.Add(btnMultiRecord)
            p.Controls.Add(btnClear)
            Dim placeButtons As Action = Sub()
                                             btnMultiRecord.Location = New Point(p.Width - 18 - btnMultiRecord.Width, 216)
                                             btnClear.Location = New Point(btnMultiRecord.Left - 10 - btnClear.Width, 216)
                                         End Sub
            AddHandler p.Resize, Sub() placeButtons()
            placeButtons()
            RefreshLines()
        End Sub

        Private Function QtyInList(itemId As Integer) As Integer
            Return _lines.Where(Function(l) l.ItemId = itemId).Sum(Function(l) l.Quantity)
        End Function

        Private Sub OnAddLine(sender As Object, e As EventArgs)
            validator.ClearAll()
            RefreshStock()
            Dim it = SelectedItem(cmbMultiItem)
            Dim qty = CInt(numMultiQty.Value)
            If it Is Nothing Then
                validator.SetError(cmbMultiItem, "Select an item to add.")
            ElseIf OnHandOf(it.ItemId) <= 0 Then
                validator.SetError(cmbMultiItem, "This item is out of stock.")
            ElseIf qty <= 0 Then
                validator.SetError(numMultiQty, "At least 1.")
            Else
                Dim already = QtyInList(it.ItemId)
                Dim left = OnHandOf(it.ItemId) - already
                If qty > left Then
                    validator.SetError(numMultiQty, If(already > 0,
                        String.Format("Only {0:N0} more ({1:N0} already listed).", Math.Max(0, left), already),
                        String.Format("Only {0:N0} available.", left)))
                End If
            End If
            If validator.HasErrors Then validator.FocusFirst() : Return

            ' Adding the same item again tops up its existing line instead of duplicating it.
            Dim existing = _lines.FirstOrDefault(Function(l) l.ItemId = it.ItemId)
            If existing IsNot Nothing Then
                existing.Quantity += qty
            Else
                _lines.Add(New StockOutLine With {.ItemId = it.ItemId, .Quantity = qty})
            End If
            numMultiQty.Value = 1
            RefreshLines()
            cmbMultiItem.Focus()
        End Sub

        Private Sub RefreshLines()
            gridLines.Rows.Clear()
            For Each l In _lines
                Dim it = _items(l.ItemId)
                Dim have = OnHandOf(l.ItemId)
                Dim idx = gridLines.Rows.Add(it.Name, have, l.Quantity, have - l.Quantity)
                Dim st = StockLevels.Classify(have - l.Quantity, it.ReorderThreshold)
                Dim cell = gridLines.Rows(idx).Cells("After")
                If l.Quantity > have Then
                    cell.Style.ForeColor = Theme.DangerRed
                    cell.ToolTipText = "More than is on hand"
                ElseIf StockLevels.NeedsReorder(st) Then
                    cell.Style.ForeColor = Theme.LowStockText
                    cell.ToolTipText = StockLevels.Label(st) & " after this stock out"
                End If
                cell.Style.Font = Theme.AppFont(10.0F, FontStyle.Bold)
            Next
            Dim units = _lines.Sum(Function(l) l.Quantity)
            lblListTitle.Text = String.Format("ITEMS TO STOCK OUT ({0})", _lines.Count)
            lblMultiTotal.Text = If(_lines.Count = 0, "", String.Format("{0} item(s), {1:N0} unit(s) in total", _lines.Count, units))
            btnMultiRecord.Text = If(_lines.Count = 0, "Review Stock Out", String.Format("Review Stock Out ({0})", _lines.Count))
            UiHelpers.ShowEmptyMessage(gridLines, "No items yet - pick an item and quantity, then click + Add.")
        End Sub

        Private Sub OnRecordMultiple(sender As Object, e As EventArgs)
            validator.ClearAll()
            RefreshStock()
            RefreshLines()
            If _lines.Count = 0 Then
                validator.SetError(cmbMultiItem, "Add at least one item to the list.")
            End If
            If cmbMultiReason.Text.Trim() = "" Then validator.SetError(cmbMultiReason, "Choose or type a reason.")
            Dim over = _lines.Where(Function(l) l.Quantity > OnHandOf(l.ItemId)).ToList()
            If over.Count > 0 Then
                Toast.Notify(Me, ModalKind.Warning, "Stock changed",
                             String.Join(vbCrLf, over.Select(Function(l) String.Format("{0}: only {1:N0} on hand now.", _items(l.ItemId).Name, Math.Max(0, OnHandOf(l.ItemId))))) &
                             vbCrLf & "Remove or re-add those lines.")
                Return
            End If
            If validator.HasErrors Then validator.FocusFirst() : Return

            If CommitStockOut(_lines.ToList(), dtMultiDate.Value, cmbMultiReason.Text.Trim(), txtMultiNotes.Text.Trim()) Then
                _lines.Clear()
                txtMultiNotes.Clear()
                RefreshLines()
            End If
        End Sub

        ''' <summary>Shows the review dialog, then saves. Returns True when the stock out was recorded.</summary>
        Private Function CommitStockOut(lines As List(Of StockOutLine), picked As DateTime, reason As String, notes As String) As Boolean
            Dim review = lines.Select(Function(l)
                                          Dim it = _items(l.ItemId)
                                          Return New StockOutReviewDialog.ReviewLine With {
                                              .ItemName = it.Name, .Unit = UnitOf(it), .OnHand = OnHandOf(l.ItemId), .Quantity = l.Quantity,
                                              .After = StockLevels.Classify(OnHandOf(l.ItemId) - l.Quantity, it.ReorderThreshold)}
                                      End Function).ToList()
            Using dlg As New StockOutReviewDialog(review, picked, reason, notes)
                Dim ok = If(ReviewOverride IsNot Nothing, ReviewOverride(dlg), dlg.ShowDialog(Me.FindForm()) = DialogResult.OK)
                If Not ok Then Return False
            End Using

            Try
                InventoryService.RecordStockOut(lines, Stamp(picked), reason, notes)
            Catch ex As InsufficientStockException
                RefreshStock()
                If _lines.Count > 0 Then RefreshLines()
                Toast.Notify(Me, ModalKind.Problem, "Nothing was recorded", ex.Message & vbCrLf & "Stock changed since you reviewed it.", 7000)
                Return False
            End Try

            RefreshStock()
            Dim units = lines.Sum(Function(l) l.Quantity)
            Dim warn = review.Where(Function(r) StockLevels.NeedsReorder(r.After)).Count()
            Toast.Notify(Me, ModalKind.Success, "Stock out recorded",
                         String.Format("{0} item(s), {1:N0} unit(s) taken out ({2}).", lines.Count, units, reason) &
                         If(warn > 0, String.Format("{0}{1} item(s) now need reordering.", vbCrLf, warn), ""))
            LoadHistory()
            Return True
        End Function

        ' ================= History filter =================
        Private Function BuildFilterBar() As Control
            Dim card As New RoundedPanel With {.Dock = DockStyle.Fill, .FillColor = Theme.CardBg,
                                       .BackColor = Theme.ContentBg, .Padding = New Padding(20, 0, 22, 0)}

            Dim row As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 10, .RowCount = 1,
                                          .BackColor = Color.Transparent}
            ' History | From | dtFrom | To | dtTo | Item | combo | spacer | Apply | Reset
            row.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))         ' History
            row.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))         ' From
            row.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 118))    ' dtFrom
            row.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))         ' To
            row.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 118))    ' dtTo
            row.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))         ' Item
            row.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 200))    ' combo (owns full width incl. arrow)
            row.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))     ' spacer -> pushes buttons right
            row.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))         ' Apply
            row.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))         ' Reset
            card.Controls.Add(row)

            Dim lblHistory As New Label With {.Text = "History", .Font = Theme.AppFont(13.0F, FontStyle.Bold),
                                      .ForeColor = Theme.TextDark, .AutoSize = True, .Anchor = AnchorStyles.Left,
                                      .Margin = New Padding(0, 0, 22, 0), .BackColor = Color.Transparent}
            Dim lblFrom As New Label With {.Text = "From", .ForeColor = Theme.TextMuted, .AutoSize = True,
                                   .Anchor = AnchorStyles.Left, .Margin = New Padding(0, 0, 8, 0), .BackColor = Color.Transparent}
            dtFrom = New DateTimePicker With {.Format = DateTimePickerFormat.Short, .Width = 112,
                                      .Anchor = AnchorStyles.Left, .Margin = New Padding(0, 0, 18, 0),
                                      .Value = DateTime.Now.AddMonths(-1)}
            Dim lblTo As New Label With {.Text = "To", .ForeColor = Theme.TextMuted, .AutoSize = True,
                                 .Anchor = AnchorStyles.Left, .Margin = New Padding(0, 0, 8, 0), .BackColor = Color.Transparent}
            dtTo = New DateTimePicker With {.Format = DateTimePickerFormat.Short, .Width = 112,
                                    .Anchor = AnchorStyles.Left, .Margin = New Padding(0, 0, 18, 0), .Value = DateTime.Now}
            Dim lblItem As New Label With {.Text = "Item", .ForeColor = Theme.TextMuted, .AutoSize = True,
                                   .Anchor = AnchorStyles.Left, .Margin = New Padding(0, 0, 8, 0), .BackColor = Color.Transparent}
            cmbFilterItem = New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = 200,
                                       .Anchor = AnchorStyles.Left, .Margin = New Padding(0), .Font = Theme.AppFont(10.0F),
                                       .DrawMode = DrawMode.OwnerDrawFixed, .ItemHeight = 20}
            AddHandler cmbFilterItem.DrawItem, AddressOf DrawFilterItem

            Dim btnApply As New Button With {.Text = "Apply", .Anchor = AnchorStyles.Right, .Margin = New Padding(0, 0, 14, 0)}
            UiHelpers.StyleAccentButton(btnApply)
            btnApply.Size = New Size(92, 34)
            AddHandler btnApply.Click, Sub(s, e)
                                           If dtFrom.Value.Date > dtTo.Value.Date Then
                                               Toast.Notify(Me, ModalKind.Warning, "Check the dates", "The From date is after the To date.")
                                               Return
                                           End If
                                           LoadHistory()
                                       End Sub

            Dim btnReset As New Button With {.Text = "Reset", .Anchor = AnchorStyles.Right, .Margin = New Padding(0)}
            UiHelpers.StyleSecondaryButton(btnReset)
            btnReset.Size = New Size(84, 34)
            AddHandler btnReset.Click, Sub(s, e)
                                           dtFrom.Value = DateTime.Now.AddMonths(-1)
                                           dtTo.Value = DateTime.Now
                                           If cmbFilterItem.Items.Count > 0 Then cmbFilterItem.SelectedIndex = 0
                                           LoadHistory()
                                       End Sub

            row.Controls.Add(lblHistory, 0, 0)
            row.Controls.Add(lblFrom, 1, 0)
            row.Controls.Add(dtFrom, 2, 0)
            row.Controls.Add(lblTo, 3, 0)
            row.Controls.Add(dtTo, 4, 0)
            row.Controls.Add(lblItem, 5, 0)
            row.Controls.Add(cmbFilterItem, 6, 0)
            ' column 7 (spacer) intentionally empty
            row.Controls.Add(btnApply, 8, 0)
            row.Controls.Add(btnReset, 9, 0)

            Return card
        End Function

        Private Sub DrawFilterItem(sender As Object, e As DrawItemEventArgs)
            Dim cmb = DirectCast(sender, ComboBox)
            Dim inList = (e.State And DrawItemState.ComboBoxEdit) <> DrawItemState.ComboBoxEdit
            Dim selected = inList AndAlso (e.State And DrawItemState.Selected) = DrawItemState.Selected

            Using b As New SolidBrush(If(selected, Theme.Highlight, Theme.CardBg))
                e.Graphics.FillRectangle(b, e.Bounds)
            End Using
            If e.Index >= 0 Then
                Dim text = cmb.GetItemText(cmb.Items(e.Index))
                Dim fore = If(selected, Color.White, Theme.TextDark)
                Dim rect = New Rectangle(e.Bounds.X + 4, e.Bounds.Y, e.Bounds.Width - 6, e.Bounds.Height)
                TextRenderer.DrawText(e.Graphics, text, cmb.Font, rect, fore,
                                      TextFormatFlags.Left Or TextFormatFlags.VerticalCenter Or TextFormatFlags.EndEllipsis)
            End If
        End Sub

        ' ================= field helpers =================
        Private Sub AddFieldLabel(parent As Control, text As String, x As Integer, y As Integer)
            parent.Controls.Add(New Label With {.Text = text, .AutoSize = True, .ForeColor = Theme.TextMuted, .Font = Theme.AppFont(8.5F, FontStyle.Bold), .Location = New Point(x, y), .BackColor = Color.Transparent})
        End Sub
        Private Sub StyleField(c As Control)
            c.BackColor = Theme.CardBg
            AddHandler c.Enter, Sub() c.BackColor = Theme.Shift(Theme.Accent, 0.86F)
            AddHandler c.Leave, Sub() c.BackColor = Theme.CardBg
        End Sub
        Private Function FieldCombo(parent As Control, label As String, x As Integer, y As Integer, w As Integer) As ComboBox
            AddFieldLabel(parent, label, x, y)
            Dim c As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = w, .Location = New Point(x, y + 22),
                                        .Font = Theme.AppFont(10.5F), .MaxDropDownItems = 14}
            StyleField(c)
            parent.Controls.Add(c)
            Return c
        End Function
        Private Function FieldReason(parent As Control, x As Integer, y As Integer, w As Integer) As ComboBox
            AddFieldLabel(parent, "REASON", x, y)
            Dim c As New ComboBox With {.Width = w, .Location = New Point(x, y + 22), .Font = Theme.AppFont(10.5F),
                                        .DropDownStyle = ComboBoxStyle.DropDown, .MaxLength = 200}
            c.Items.AddRange(Reasons)
            c.SelectedIndex = 0
            StyleField(c)
            parent.Controls.Add(c)
            Return c
        End Function
        Private Function FieldNumeric(parent As Control, label As String, x As Integer, y As Integer, w As Integer) As NumericUpDown
            AddFieldLabel(parent, label, x, y)
            Dim n As New NumericUpDown With {.Minimum = 1, .Maximum = 1000000, .Value = 1, .Width = w, .Location = New Point(x, y + 22),
                                             .Font = Theme.AppFont(10.5F), .BorderStyle = BorderStyle.FixedSingle, .ThousandsSeparator = True}
            StyleField(n)
            parent.Controls.Add(n)
            Return n
        End Function
        Private Function FieldDate(parent As Control, label As String, x As Integer, y As Integer) As DateTimePicker
            AddFieldLabel(parent, label, x, y)
            ' No future dates: a stock movement cannot have happened tomorrow.
            Dim d As New DateTimePicker With {.Format = DateTimePickerFormat.Short, .Width = 160, .Location = New Point(x, y + 22),
                                              .Font = Theme.AppFont(10.5F), .MaxDate = DateTime.Today.AddDays(1).AddSeconds(-1), .Value = DateTime.Now}
            parent.Controls.Add(d)
            Return d
        End Function
        Private Function FieldText(parent As Control, label As String, x As Integer, y As Integer, w As Integer, maxLen As Integer) As TextBox
            AddFieldLabel(parent, label, x, y)
            Dim t As New TextBox With {.Width = w, .Location = New Point(x, y + 22), .Font = Theme.AppFont(10.5F),
                                       .BorderStyle = BorderStyle.FixedSingle, .MaxLength = maxLen}
            StyleField(t)
            parent.Controls.Add(t)
            Return t
        End Function
        ''' <summary>Right-aligned "On hand: 12 pcs" note on the same line as the ITEM caption.</summary>
        Private Function HintLabel(parent As Control, field As Control) As Label
            Dim l As New Label With {.AutoSize = True, .Font = Theme.AppFont(8.75F, FontStyle.Bold), .ForeColor = Theme.TextMuted,
                                     .BackColor = Color.Transparent, .Location = New Point(field.Right - 10, field.Top - 22)}
            parent.Controls.Add(l)
            l.Tag = field
            Return l
        End Function
        Private Function PreviewLabel(parent As Control, x As Integer, y As Integer) As Label
            Dim l As New Label With {.AutoSize = True, .Font = Theme.AppFont(9.75F), .ForeColor = Theme.TextMuted,
                                     .BackColor = Color.Transparent, .Location = New Point(x, y)}
            parent.Controls.Add(l)
            Return l
        End Function

        Private Sub UpdateItemHint(hint As Label, combo As ComboBox)
            Dim it = SelectedItem(combo)
            If it Is Nothing Then hint.Text = "" : Return
            Dim have = OnHandOf(it.ItemId)
            Dim st = StockLevels.Classify(have, it.ReorderThreshold)
            hint.Text = String.Format("On hand: {0:N0} {1}  -  {2}", have, UnitOf(it), StockLevels.Label(st))
            hint.ForeColor = Theme.StatusText(st)
            hint.Left = combo.Right - hint.Width
        End Sub

        ' ================= data =================
        Private Sub LoadItemsIntoCombos()
            Dim items = ItemRepository.GetAll()
            _items = items.ToDictionary(Function(i) i.ItemId)
            RefreshStock()
            SetupItemCombo(cmbInItem, New List(Of Item)(items))
            SetupItemCombo(cmbOutItem, New List(Of Item)(items))
            SetupItemCombo(cmbMultiItem, New List(Of Item)(items))
            Dim filterList As New List(Of Item) From {New Item With {.ItemId = 0, .Name = "All items"}}
            filterList.AddRange(items)
            cmbFilterItem.DisplayMember = "Name"
            cmbFilterItem.ValueMember = "ItemId"
            cmbFilterItem.DataSource = filterList
            cmbFilterItem.SelectedIndex = 0
            UpdateInPreview()
            UpdateOutPreview()
            UpdateItemHint(lblMultiHint, cmbMultiItem)
        End Sub

        Private Sub SetupItemCombo(cmb As ComboBox, items As List(Of Item))
            cmb.DisplayMember = "Name"
            cmb.ValueMember = "ItemId"
            cmb.DataSource = items
        End Sub

        Private Sub RefreshStock()
            _onHand = InventoryService.GetOnHandByItem()
        End Sub

        Private Function OnHandOf(itemId As Integer) As Integer
            Dim v As Integer
            Return If(_onHand.TryGetValue(itemId, v), v, 0)
        End Function

        Private Function SelectedItem(cmb As ComboBox) As Item
            If cmb.SelectedValue Is Nothing Then Return Nothing
            Dim it As Item = Nothing
            Return If(_items.TryGetValue(Convert.ToInt32(cmb.SelectedValue), it), it, Nothing)
        End Function

        Private Shared Function UnitOf(it As Item) As String
            Return If(String.IsNullOrWhiteSpace(it.Unit), "unit(s)", it.Unit)
        End Function

        ''' <summary>The picked date with the current time of day, so same-day entries keep their order.</summary>
        Private Shared Function Stamp(picked As DateTime) As DateTime
            Return picked.Date.Add(DateTime.Now.TimeOfDay)
        End Function

        Private Sub LoadHistory()
            If grid Is Nothing Then Return
            grid.Rows.Clear()
            Dim itemId As Integer? = Nothing
            If cmbFilterItem.SelectedValue IsNot Nothing AndAlso Convert.ToInt32(cmbFilterItem.SelectedValue) > 0 Then
                itemId = Convert.ToInt32(cmbFilterItem.SelectedValue)
            End If
            For Each t In TransactionRepository.Query(itemId:=itemId, fromDate:=dtFrom.Value, toDate:=dtTo.Value)
                Dim detail = If(t.Type = "In", t.Source, t.Reason)
                Dim idx = grid.Rows.Add(t.TransactionDate, t.ItemName, If(t.Type = "Out", "Stock Out", "Stock In"), t.Quantity, detail, t.Notes)
                UiHelpers.SetPill(grid.Rows(idx), "Type", Theme.TypePill(t.Type))
            Next
            UiHelpers.ShowEmptyMessage(grid, "No stock movement in this date range.")
        End Sub

        Private Sub InitializeComponent()
            Me.SuspendLayout()
            Me.Name = "StockInOutControl"
            Me.ResumeLayout(False)
        End Sub
    End Class
End Namespace
