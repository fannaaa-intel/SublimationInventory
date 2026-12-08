Imports System.Drawing
Imports System.Windows.Forms
Imports SublimationInventory.Data
Imports SublimationInventory.Models
Imports SublimationInventory.Services
Imports SublimationInventory.UI

Namespace Forms
    ''' <summary>
    ''' Stock In and Stock Out, each as Individual (one item) or Multiple (many items in
    ''' one go). All four tabs work the same way: fill in, review, confirm. Problems are
    ''' shown on the field itself (red outline + message) rather than in a message box,
    ''' every entry is reviewed before it is saved, and a non-blocking toast confirms it.
    ''' A cashier only sees the two Stock Out tabs.
    ''' </summary>
    Public Class StockInOutControl
        Inherits UserControl

        ''' <summary>The controls of one tab. Individual and Multiple tabs share this shape.</summary>
        Private Class EntryForm
            Public IsIn As Boolean
            Public IsMulti As Boolean
            Public Page As Panel
            Public CmbItem As ComboBox
            Public NumQty As NumericUpDown
            Public DtDate As DateTimePicker
            ''' <summary>Reason (stock out, required).</summary>
            Public CmbReason As ComboBox
            ''' <summary>Source / supplier (stock in, optional).</summary>
            Public TxtSource As TextBox
            Public TxtNotes As TextBox
            Public LblHint As Label
            Public LblPreview As Label
            Public GridLines As DataGridView
            Public LblListTitle As Label
            Public LblTotal As Label
            Public BtnReview As Button
            Public ReadOnly Lines As New List(Of StockOutLine)()

            Public ReadOnly Property Verb As String
                Get
                    Return If(IsIn, "Stock In", "Stock Out")
                End Get
            End Property

            Public ReadOnly Property Detail As String
                Get
                    Return If(IsIn, TxtSource.Text.Trim(), CmbReason.Text.Trim())
                End Get
            End Property
        End Class

        Private ReadOnly _allowStockIn As Boolean
        Private cmbFilterItem As ComboBox
        Private dtFrom, dtTo As DateTimePicker
        Private grid As DataGridView

        Private ReadOnly forms As New List(Of EntryForm)()
        Private ReadOnly tabBtns As New List(Of Button)()
        Private indicator As Panel
        Private _tab As Integer

        Private ReadOnly validator As New InlineValidator()
        Private _items As New Dictionary(Of Integer, Item)()
        Private _onHand As New Dictionary(Of Integer, Integer)()

        ''' <summary>Test hook: when set, replaces the review dialog (returns True to confirm).</summary>
        Friend Shared ReviewOverride As Func(Of StockReviewDialog, Boolean)

        Private Shared ReadOnly Reasons As Object() = {"Used in order", "Damaged", "Sample", "Adjustment", "Returned to supplier", "Other"}

        ''' <param name="allowStockIn">False for a cashier: only the Stock Out tabs are shown.</param>
        Public Sub New(Optional allowStockIn As Boolean = True)
            _allowStockIn = allowStockIn
            Me.BackColor = Theme.ContentBg
            Me.Padding = New Padding(28, 22, 28, 22)
            Build()
            LoadItemsIntoCombos()
            LoadHistory()
        End Sub

        Private Sub Build()
            Dim root As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 4, .BackColor = Theme.ContentBg}
            root.RowStyles.Add(New RowStyle(SizeType.Absolute, 46))
            root.RowStyles.Add(New RowStyle(SizeType.Absolute, 340))
            root.RowStyles.Add(New RowStyle(SizeType.Absolute, 70))
            root.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
            Me.Controls.Add(root)

            root.Controls.Add(New Label With {.Text = If(_allowStockIn, "Stock In / Out", "Stock Out"), .Font = Theme.AppFont(20.0F, FontStyle.Bold),
                                              .ForeColor = Theme.TextDark, .AutoSize = True}, 0, 0)

            ' ---------- Entry card with underline-style tabs ----------
            Dim card As New RoundedPanel With {.Dock = DockStyle.Fill, .FillColor = Theme.CardBg, .BackColor = Theme.ContentBg, .Padding = New Padding(2)}
            root.Controls.Add(card, 0, 1)

            Dim strip As New Panel With {.Dock = DockStyle.Top, .Height = 50, .BackColor = Theme.CardBg}
            card.Controls.Add(strip)

            Dim content As New Panel With {.Dock = DockStyle.Fill, .BackColor = Theme.CardBg}
            card.Controls.Add(content)
            content.BringToFront()

            ' In tabs first, then Out tabs - same order, same behaviour in both groups.
            If _allowStockIn Then
                forms.Add(NewForm(True, False))
                forms.Add(NewForm(True, True))
            End If
            forms.Add(NewForm(False, False))
            forms.Add(NewForm(False, True))

            Dim tabFont = Theme.AppFont(11.0F, FontStyle.Bold)
            Dim x = 16
            Dim groupGapX = -1
            For i = 0 To forms.Count - 1
                Dim f = forms(i)
                Dim text = f.Verb & If(f.IsMulti, " - Multiple", " - Individual")
                If i > 0 AndAlso f.IsIn <> forms(i - 1).IsIn Then
                    groupGapX = x + 6      ' divider between the In and Out groups
                    x += 14
                End If
                Dim w = TextRenderer.MeasureText(text, tabFont).Width + 26
                Dim b = MakeTab(text, x, w)
                Dim idx = i
                AddHandler b.Click, Sub(s, e) SelectTab(idx)
                strip.Controls.Add(b)
                tabBtns.Add(b)
                x += w + 6
                content.Controls.Add(f.Page)
                If f.IsMulti Then BuildMultiTab(f) Else BuildSingleTab(f)
            Next
            AddHandler strip.Paint, Sub(s, e)
                                        Using p As New Pen(Theme.BorderStrong)
                                            e.Graphics.DrawLine(p, 12, strip.Height - 1, strip.Width - 12, strip.Height - 1)
                                            If groupGapX > 0 Then e.Graphics.DrawLine(p, groupGapX, 16, groupGapX, strip.Height - 14)
                                        End Using
                                    End Sub
            indicator = New Panel With {.Height = 3, .BackColor = Theme.Accent}
            strip.Controls.Add(indicator)
            indicator.BringToFront()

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

        Private Function NewForm(isIn As Boolean, isMulti As Boolean) As EntryForm
            Return New EntryForm With {.IsIn = isIn, .IsMulti = isMulti,
                                       .Page = New Panel With {.Dock = DockStyle.Fill, .BackColor = Theme.CardBg}}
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
            If forms.Count = 0 Then Return
            _tab = idx
            validator.ClearAll()
            For i = 0 To forms.Count - 1
                forms(i).Page.Visible = (i = idx)
                tabBtns(i).ForeColor = If(i = idx, Theme.Accent, Theme.TextMuted)
                tabBtns(i).Font = Theme.AppFont(11.0F, If(i = idx, FontStyle.Bold, FontStyle.Regular))
            Next
            indicator.Width = tabBtns(idx).Width
            indicator.Left = tabBtns(idx).Left
            indicator.Top = tabBtns(idx).Parent.Height - 3
        End Sub

        ' ================= Individual (one item) =================
        Private Sub BuildSingleTab(f As EntryForm)
            Dim p = f.Page
            f.CmbItem = FieldCombo(p, "ITEM", 22, RowA, 340)
            f.LblHint = HintLabel(p, f.CmbItem)
            f.NumQty = FieldNumeric(p, "QUANTITY", 384, RowA, 150)
            f.DtDate = FieldDate(p, "DATE", 556, RowA, 180)
            If f.IsIn Then
                f.TxtSource = FieldText(p, "SOURCE / SUPPLIER (OPTIONAL)", 22, RowB, 340, 200, "e.g. Supplier name or delivery #", FieldBox.GlyphTruck)
            Else
                f.CmbReason = FieldReason(p, 22, RowB, 340)
            End If
            f.TxtNotes = FieldText(p, "NOTES (OPTIONAL)", 384, RowB, 352, 500, "Anything worth remembering", FieldBox.GlyphNote)
            f.BtnReview = New Button With {.Text = "Review " & f.Verb, .Location = New Point(22, RowC), .Width = 220}
            UiHelpers.StyleAccentButton(f.BtnReview)
            f.BtnReview.Height = 42
            AddHandler f.BtnReview.Click, Sub() OnReviewSingle(f)
            p.Controls.Add(f.BtnReview)
            p.Controls.Add(ShortcutNote("Ctrl+Enter to review", 22, RowC + 50))
            f.LblPreview = PreviewLabel(p, 262, RowC + 11)
            AddHandler f.CmbItem.SelectedIndexChanged, Sub() UpdatePreview(f)
            AddHandler f.CmbItem.TextChanged, Sub() UpdatePreview(f)
            AddHandler f.NumQty.ValueChanged, Sub() UpdatePreview(f)
        End Sub

        ''' <summary>"12 pcs on hand -> 7 pcs after" line beside the review button.</summary>
        Private Sub UpdatePreview(f As EntryForm)
            UpdateItemHint(f.LblHint, f.CmbItem)
            If f.LblPreview Is Nothing Then Return
            Dim it = SelectedItem(f.CmbItem)
            If it Is Nothing Then f.LblPreview.Text = "" : Return
            Dim have = OnHandOf(it.ItemId)
            Dim qty = CInt(f.NumQty.Value)
            If f.IsIn Then
                Dim st = StockLevels.Classify(have + qty, it.ReorderThreshold)
                f.LblPreview.ForeColor = Theme.TextMuted
                f.LblPreview.Text = String.Format("{0:N0} {2} on hand  ->  {1:N0} {2} after  ({3})", have, have + qty, UnitOf(it), StockLevels.Label(st))
            ElseIf have <= 0 Then
                f.LblPreview.ForeColor = Theme.DangerRed
                f.LblPreview.Text = "This item is out of stock - record a stock in first."
            ElseIf qty > have Then
                f.LblPreview.ForeColor = Theme.DangerRed
                f.LblPreview.Text = String.Format("Only {0:N0} {1} available - reduce the quantity.", have, UnitOf(it))
            Else
                Dim st = StockLevels.Classify(have - qty, it.ReorderThreshold)
                f.LblPreview.ForeColor = If(StockLevels.NeedsReorder(st), Theme.LowStockText, Theme.TextMuted)
                f.LblPreview.Text = String.Format("{0:N0} {2} on hand  ->  {1:N0} {2} after  ({3})", have, have - qty, UnitOf(it), StockLevels.Label(st))
            End If
        End Sub

        Private Sub OnReviewSingle(f As EntryForm)
            validator.ClearAll()
            RefreshStock()   ' validate against the latest figures, not the ones loaded with the screen
            Dim it = SelectedItem(f.CmbItem)
            Dim qty = CInt(f.NumQty.Value)
            If it Is Nothing Then
                validator.SetError(f.CmbItem, If(f.IsIn, "Select the item you received.", "Select the item to take out."))
            ElseIf Not f.IsIn AndAlso OnHandOf(it.ItemId) <= 0 Then
                validator.SetError(f.CmbItem, "This item is out of stock.")
            ElseIf Not f.IsIn AndAlso qty > OnHandOf(it.ItemId) Then
                validator.SetError(f.NumQty, String.Format("Only {0:N0} available.", OnHandOf(it.ItemId)))
            End If
            If qty <= 0 Then validator.SetError(f.NumQty, "Enter a quantity of at least 1.")
            If Not f.IsIn AndAlso f.Detail = "" Then validator.SetError(f.CmbReason, "Choose or type a reason.")
            If validator.HasErrors Then
                validator.FocusFirst()
                UpdatePreview(f)
                Return
            End If

            Dim lines = New List(Of StockOutLine) From {New StockOutLine With {.ItemId = it.ItemId, .Quantity = qty}}
            If Commit(f, lines) Then
                f.TxtNotes.Clear() : f.NumQty.Value = 1
                If f.IsIn Then f.TxtSource.Clear()
                UpdatePreview(f)
                ' Ready for the next entry straight away.
                f.CmbItem.Focus()
            End If
        End Sub

        ' ================= Multiple (many items in one go) =================
        Private Sub BuildMultiTab(f As EntryForm)
            Dim p = f.Page
            f.CmbItem = FieldCombo(p, "ITEM", 22, RowA, 272)
            f.LblHint = HintLabel(p, f.CmbItem)
            f.NumQty = FieldNumeric(p, "QUANTITY", 308, RowA, 100)
            Dim btnAdd As New Button With {.Text = "+  Add", .Location = New Point(420, RowA + 22), .Size = New Size(80, 40)}
            UiHelpers.StyleNavyButton(btnAdd)
            btnAdd.Height = 40
            AddHandler btnAdd.Click, Sub() OnAddLine(f)
            p.Controls.Add(btnAdd)
            ' Enter in the item or quantity field adds the line - no mouse needed.
            Dim addOnEnter As KeyEventHandler = Sub(s, e)
                                                     If e.KeyCode = Keys.Enter AndAlso e.Modifiers = Keys.None AndAlso Not f.CmbItem.DroppedDown Then
                                                         e.SuppressKeyPress = True
                                                         OnAddLine(f)
                                                     End If
                                                 End Sub
            AddHandler f.NumQty.KeyDown, addOnEnter
            AddHandler f.CmbItem.KeyDown, addOnEnter

            f.DtDate = FieldDate(p, "DATE", 22, RowB, 164)
            If f.IsIn Then
                f.TxtSource = FieldText(p, "SOURCE / SUPPLIER (OPTIONAL)", 200, RowB, 300, 200, "Supplier or delivery #", FieldBox.GlyphTruck)
            Else
                f.CmbReason = FieldReason(p, 200, RowB, 300)
            End If
            f.TxtNotes = FieldText(p, "NOTES (OPTIONAL)", 22, RowC - 6, 478, 500, "Anything worth remembering", FieldBox.GlyphNote)
            p.Controls.Add(ShortcutNote("Enter adds the line  ·  Ctrl+Enter reviews the list", 22, RowC + 60))
            AddHandler f.CmbItem.SelectedIndexChanged, Sub() UpdateItemHint(f.LblHint, f.CmbItem)
            AddHandler f.CmbItem.TextChanged, Sub() UpdateItemHint(f.LblHint, f.CmbItem)

            ' ---- right side: the pending list ----
            Const ListX As Integer = 528
            f.LblListTitle = New Label With {.AutoSize = True, .ForeColor = Theme.TextMuted,
                                             .Font = Theme.AppFont(8.5F, FontStyle.Bold), .Location = New Point(ListX, RowA), .BackColor = Color.Transparent}
            p.Controls.Add(f.LblListTitle)

            Dim gl As New DataGridView With {.Location = New Point(ListX, RowA + 22), .Size = New Size(Math.Max(200, p.Width - ListX - 18), 182),
                                             .Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right}
            f.GridLines = gl
            UiHelpers.StyleGrid(gl)
            gl.ColumnHeadersHeight = 34
            gl.RowTemplate.Height = 34
            gl.BorderStyle = BorderStyle.FixedSingle
            gl.ColumnHeadersDefaultCellStyle.Font = Theme.AppFont(9.5F, FontStyle.Bold)
            gl.DefaultCellStyle.Font = Theme.AppFont(10.0F)
            gl.Columns.Add("Item", "Item")
            gl.Columns.Add("OnHand", "On Hand")
            gl.Columns.Add("Qty", If(f.IsIn, "Add", "Qty"))
            gl.Columns.Add("After", "After")
            UiHelpers.SetMinColumnWidths(gl, 120, 88, 56, 64)
            UiHelpers.SetFillWeights(gl, 46, 18, 16, 20)
            UiHelpers.AlignRight(gl, "OnHand", "Qty", "After")
            For Each c As DataGridViewColumn In gl.Columns
                c.SortMode = DataGridViewColumnSortMode.NotSortable
            Next
            ' Same icon style as the Supplies screen's row actions.
            UiHelpers.AddIconColumn(gl, "Remove", "", New UiHelpers.GridIcon With {
                .Glyph = UiHelpers.IconCancel, .Fallback = "X", .Color = Theme.DangerRed, .Tooltip = "Remove from the list",
                .OnClick = Sub(row)
                               If row >= 0 AndAlso row < f.Lines.Count Then
                                   f.Lines.RemoveAt(row)
                                   RefreshLines(f)
                               End If
                           End Sub})
            p.Controls.Add(gl)
            AddHandler p.Resize, Sub() gl.Width = Math.Max(200, p.Width - ListX - 18)

            f.LblTotal = New Label With {.AutoSize = True, .ForeColor = Theme.TextDark, .Font = Theme.AppFont(10.0F, FontStyle.Bold),
                                         .Location = New Point(ListX, RowA + 222), .BackColor = Color.Transparent}
            p.Controls.Add(f.LblTotal)

            f.BtnReview = New Button With {.Size = New Size(190, 40), .Anchor = AnchorStyles.Top Or AnchorStyles.Right}
            UiHelpers.StyleAccentButton(f.BtnReview)
            f.BtnReview.Height = 40
            AddHandler f.BtnReview.Click, Sub() OnReviewMultiple(f)
            Dim btnClear As New Button With {.Text = "Clear List", .Size = New Size(110, 40), .Anchor = AnchorStyles.Top Or AnchorStyles.Right}
            UiHelpers.StyleSecondaryButton(btnClear)
            btnClear.Height = 40
            AddHandler btnClear.Click, Sub()
                                           If f.Lines.Count = 0 Then Return
                                           f.Lines.Clear()
                                           RefreshLines(f)
                                       End Sub
            p.Controls.Add(f.BtnReview)
            p.Controls.Add(btnClear)
            Dim placeButtons As Action = Sub()
                                             f.BtnReview.Location = New Point(p.Width - 18 - f.BtnReview.Width, RowA + 214)
                                             btnClear.Location = New Point(f.BtnReview.Left - 10 - btnClear.Width, RowA + 214)
                                         End Sub
            AddHandler p.Resize, Sub() placeButtons()
            placeButtons()
            RefreshLines(f)
        End Sub

        Private Sub OnAddLine(f As EntryForm)
            validator.ClearAll()
            RefreshStock()
            Dim it = SelectedItem(f.CmbItem)
            Dim qty = CInt(f.NumQty.Value)
            If it Is Nothing Then
                validator.SetError(f.CmbItem, "Select an item to add.")
            ElseIf qty <= 0 Then
                validator.SetError(f.NumQty, "At least 1.")
            ElseIf Not f.IsIn Then
                If OnHandOf(it.ItemId) <= 0 Then
                    validator.SetError(f.CmbItem, "This item is out of stock.")
                Else
                    Dim already = f.Lines.Where(Function(l) l.ItemId = it.ItemId).Sum(Function(l) l.Quantity)
                    Dim left = OnHandOf(it.ItemId) - already
                    If qty > left Then
                        validator.SetError(f.NumQty, If(already > 0,
                            String.Format("Only {0:N0} more ({1:N0} already listed).", Math.Max(0, left), already),
                            String.Format("Only {0:N0} available.", left)))
                    End If
                End If
            End If
            If validator.HasErrors Then validator.FocusFirst() : Return

            ' Adding the same item again tops up its existing line instead of duplicating it.
            Dim existing = f.Lines.FirstOrDefault(Function(l) l.ItemId = it.ItemId)
            If existing IsNot Nothing Then
                existing.Quantity += qty
            Else
                f.Lines.Add(New StockOutLine With {.ItemId = it.ItemId, .Quantity = qty})
            End If
            f.NumQty.Value = 1
            RefreshLines(f)
            f.CmbItem.Focus()
        End Sub

        Private Sub RefreshLines(f As EntryForm)
            Dim gl = f.GridLines
            gl.Rows.Clear()
            Dim sign = If(f.IsIn, 1, -1)
            For Each l In f.Lines
                Dim it = _items(l.ItemId)
                Dim have = OnHandOf(l.ItemId)
                Dim after = have + sign * l.Quantity
                Dim idx = gl.Rows.Add(it.Name, have, l.Quantity, after)
                Dim st = StockLevels.Classify(after, it.ReorderThreshold)
                Dim cell = gl.Rows(idx).Cells("After")
                If Not f.IsIn AndAlso l.Quantity > have Then
                    cell.Style.ForeColor = Theme.DangerRed
                    cell.ToolTipText = "More than is on hand"
                ElseIf Not f.IsIn AndAlso StockLevels.NeedsReorder(st) Then
                    cell.Style.ForeColor = Theme.LowStockText
                    cell.ToolTipText = StockLevels.Label(st) & " after this stock out"
                ElseIf f.IsIn Then
                    cell.Style.ForeColor = Theme.OkGreen
                    cell.ToolTipText = StockLevels.Label(st) & " after this stock in"
                End If
                cell.Style.Font = Theme.AppFont(10.0F, FontStyle.Bold)
            Next
            Dim units = f.Lines.Sum(Function(l) l.Quantity)
            f.LblListTitle.Text = String.Format("ITEMS TO {0} ({1})", f.Verb.ToUpperInvariant(), f.Lines.Count)
            f.LblTotal.Text = If(f.Lines.Count = 0, "", String.Format("{0} item(s), {1:N0} unit(s) in total", f.Lines.Count, units))
            f.BtnReview.Text = If(f.Lines.Count = 0, "Review " & f.Verb, String.Format("Review {0} ({1})", f.Verb, f.Lines.Count))
            UiHelpers.ShowEmptyMessage(gl, "No items yet - pick an item and quantity, then click + Add.")
        End Sub

        Private Sub OnReviewMultiple(f As EntryForm)
            validator.ClearAll()
            RefreshStock()
            RefreshLines(f)
            If f.Lines.Count = 0 Then validator.SetError(f.CmbItem, "Add at least one item to the list.")
            If Not f.IsIn AndAlso f.Detail = "" Then validator.SetError(f.CmbReason, "Choose or type a reason.")
            If Not f.IsIn Then
                Dim over = f.Lines.Where(Function(l) l.Quantity > OnHandOf(l.ItemId)).ToList()
                If over.Count > 0 Then
                    Toast.Notify(Me, ModalKind.Warning, "Stock changed",
                                 String.Join(vbCrLf, over.Select(Function(l) String.Format("{0}: only {1:N0} on hand now.", _items(l.ItemId).Name, Math.Max(0, OnHandOf(l.ItemId))))) &
                                 vbCrLf & "Remove or re-add those lines.")
                    Return
                End If
            End If
            If validator.HasErrors Then validator.FocusFirst() : Return

            If Commit(f, f.Lines.ToList()) Then
                f.Lines.Clear()
                f.TxtNotes.Clear()
                If f.IsIn Then f.TxtSource.Clear()
                RefreshLines(f)
            End If
        End Sub

        ' ================= review + save (shared by all four tabs) =================
        ''' <summary>Shows the review dialog, then saves. Returns True when the entry was recorded.</summary>
        Private Function Commit(f As EntryForm, lines As List(Of StockOutLine)) As Boolean
            Dim sign = If(f.IsIn, 1, -1)
            Dim review = lines.Select(Function(l)
                                          Dim it = _items(l.ItemId)
                                          Return New StockReviewDialog.ReviewLine With {
                                              .ItemName = it.Name, .Unit = UnitOf(it), .OnHand = OnHandOf(l.ItemId), .Quantity = l.Quantity,
                                              .After = StockLevels.Classify(OnHandOf(l.ItemId) + sign * l.Quantity, it.ReorderThreshold)}
                                      End Function).ToList()
            Dim picked = f.DtDate.Value
            Dim detail = f.Detail
            Dim notes = f.TxtNotes.Text.Trim()
            Using dlg As New StockReviewDialog(review, picked, detail, notes, f.IsIn)
                Dim ok = If(ReviewOverride IsNot Nothing, ReviewOverride(dlg), dlg.ShowDialog(Me.FindForm()) = DialogResult.OK)
                If Not ok Then Return False
            End Using

            If f.IsIn Then
                InventoryService.RecordStockIn(lines, Stamp(picked), detail, notes)
            Else
                Try
                    InventoryService.RecordStockOut(lines, Stamp(picked), detail, notes)
                Catch ex As InsufficientStockException
                    RefreshStock()
                    If f.IsMulti Then RefreshLines(f)
                    Toast.Notify(Me, ModalKind.Problem, "Nothing was recorded", ex.Message & vbCrLf & "Stock changed since you reviewed it.", 7000)
                    Return False
                End Try
            End If

            RefreshStock()
            RefreshAllHints()
            Dim units = lines.Sum(Function(l) l.Quantity)
            If f.IsIn Then
                Toast.Notify(Me, ModalKind.Success, "Stock in recorded",
                             String.Format("{0} item(s), {1:N0} unit(s) added{2}.", lines.Count, units,
                                           If(detail = "", "", " from " & detail)))
            Else
                Dim warn = review.Where(Function(r) StockLevels.NeedsReorder(r.After)).Count()
                Toast.Notify(Me, ModalKind.Success, "Stock out recorded",
                             String.Format("{0} item(s), {1:N0} unit(s) taken out ({2}).", lines.Count, units, detail) &
                             If(warn > 0, String.Format("{0}{1} item(s) now need reordering.", vbCrLf, warn), ""))
            End If
            LoadHistory()
            Return True
        End Function

        ''' <summary>Stock changed: every tab's on-hand hint and pending list must show the new figures.</summary>
        Private Sub RefreshAllHints()
            For Each f In forms
                If f.IsMulti Then
                    UpdateItemHint(f.LblHint, f.CmbItem)
                    RefreshLines(f)
                Else
                    UpdatePreview(f)
                End If
            Next
        End Sub

        ' ================= History filter =================
        Private Function BuildFilterBar() As Control
            Dim card As New RoundedPanel With {.Dock = DockStyle.Fill, .FillColor = Theme.CardBg,
                                       .BackColor = Theme.ContentBg, .Padding = New Padding(20, 0, 22, 0)}

            Dim row As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 10, .RowCount = 1,
                                          .BackColor = Color.Transparent}
            ' History | From | dtFrom | To | dtTo | Item | combo | spacer | Apply | Reset
            row.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))         ' History
            row.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))         ' From
            row.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 150))    ' dtFrom
            row.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))         ' To
            row.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 150))    ' dtTo
            row.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))         ' Item
            row.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 232))    ' combo (owns full width incl. arrow)
            row.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))     ' spacer -> pushes buttons right
            row.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))         ' Apply
            row.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))         ' Reset
            card.Controls.Add(row)

            Dim lblHistory As New Label With {.Text = "History", .Font = Theme.AppFont(13.0F, FontStyle.Bold),
                                      .ForeColor = Theme.TextDark, .AutoSize = True, .Anchor = AnchorStyles.Left,
                                      .Margin = New Padding(0, 0, 22, 0), .BackColor = Color.Transparent}
            Dim lblFrom As New Label With {.Text = "From", .ForeColor = Theme.TextMuted, .AutoSize = True,
                                   .Anchor = AnchorStyles.Left, .Margin = New Padding(0, 0, 8, 0), .BackColor = Color.Transparent}
            dtFrom = New DateTimePicker With {.Format = DateTimePickerFormat.Short, .Width = 132, .Font = Theme.AppFont(10.0F),
                                      .Anchor = AnchorStyles.Left, .Margin = New Padding(0, 0, 18, 0),
                                      .Value = DateTime.Now.AddMonths(-1)}
            Dim lblTo As New Label With {.Text = "To", .ForeColor = Theme.TextMuted, .AutoSize = True,
                                 .Anchor = AnchorStyles.Left, .Margin = New Padding(0, 0, 8, 0), .BackColor = Color.Transparent}
            dtTo = New DateTimePicker With {.Format = DateTimePickerFormat.Short, .Width = 132, .Font = Theme.AppFont(10.0F),
                                    .Anchor = AnchorStyles.Left, .Margin = New Padding(0, 0, 18, 0), .Value = DateTime.Now}
            Dim lblItem As New Label With {.Text = "Item", .ForeColor = Theme.TextMuted, .AutoSize = True,
                                   .Anchor = AnchorStyles.Left, .Margin = New Padding(0, 0, 8, 0), .BackColor = Color.Transparent}
            cmbFilterItem = New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = 224,
                                       .Anchor = AnchorStyles.Left, .Margin = New Padding(0), .Font = Theme.AppFont(10.0F),
                                       .MaxDropDownItems = 14}

            Dim btnApply As New Button With {.Text = "Apply", .Anchor = AnchorStyles.Right, .Margin = New Padding(0, 0, 14, 0)}
            UiHelpers.StyleAccentButton(btnApply)
            btnApply.Size = New Size(92, 40)
            AddHandler btnApply.Click, Sub(s, e)
                                           If dtFrom.Value.Date > dtTo.Value.Date Then
                                               Toast.Notify(Me, ModalKind.Warning, "Check the dates", "The From date is after the To date.")
                                               Return
                                           End If
                                           LoadHistory()
                                       End Sub

            Dim btnReset As New Button With {.Text = "Reset", .Anchor = AnchorStyles.Right, .Margin = New Padding(0)}
            UiHelpers.StyleSecondaryButton(btnReset)
            btnReset.Size = New Size(84, 40)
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
            FieldBox.Wrap(dtFrom, FieldBox.GlyphCalendar)
            FieldBox.Wrap(dtTo, FieldBox.GlyphCalendar)
            FieldBox.Wrap(cmbFilterItem, FieldBox.GlyphBox)

            Return card
        End Function

        ' ================= field helpers =================
        ' Three rows of fields: caption (22px) + 40px field + room for an inline error.
        Private Const RowA As Integer = 14
        Private Const RowB As Integer = 98
        Private Const RowC As Integer = 188

        Private Sub AddFieldLabel(parent As Control, text As String, x As Integer, y As Integer)
            parent.Controls.Add(New Label With {.Text = text, .AutoSize = True, .ForeColor = Theme.TextMuted, .Font = Theme.AppFont(8.5F, FontStyle.Bold), .Location = New Point(x, y), .BackColor = Color.Transparent})
        End Sub

        Private Function ShortcutNote(text As String, x As Integer, y As Integer) As Label
            Return New Label With {.Text = text, .AutoSize = True, .ForeColor = Theme.TextMuted, .Font = Theme.AppFont(8.5F),
                                   .Location = New Point(x, y), .BackColor = Color.Transparent}
        End Function

        ''' <summary>
        ''' Item picker: type part of a name to filter the list (auto-complete), or open it
        ''' and pick. A typed name that matches an item exactly is selected on leaving.
        ''' </summary>
        Private Function FieldCombo(parent As Control, label As String, x As Integer, y As Integer, w As Integer) As ComboBox
            AddFieldLabel(parent, label, x, y)
            Dim c As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDown, .Width = w, .Location = New Point(x, y + 22),
                                        .Font = Theme.AppFont(10.5F), .MaxDropDownItems = 14,
                                        .AutoCompleteMode = AutoCompleteMode.SuggestAppend, .AutoCompleteSource = AutoCompleteSource.ListItems}
            AddHandler c.Leave, Sub()
                                    If c.SelectedIndex >= 0 AndAlso c.GetItemText(c.SelectedItem) = c.Text Then Return
                                    Dim idx = c.FindStringExact(c.Text.Trim())
                                    If idx >= 0 Then c.SelectedIndex = idx
                                End Sub
            parent.Controls.Add(c)
            FieldBox.Wrap(c, FieldBox.GlyphSearch, "Type to search items")
            Return c
        End Function
        Private Function FieldReason(parent As Control, x As Integer, y As Integer, w As Integer) As ComboBox
            AddFieldLabel(parent, "REASON", x, y)
            Dim c As New ComboBox With {.Width = w, .Location = New Point(x, y + 22), .Font = Theme.AppFont(10.5F),
                                        .DropDownStyle = ComboBoxStyle.DropDown, .MaxLength = 200}
            c.Items.AddRange(Reasons)
            c.SelectedIndex = 0
            parent.Controls.Add(c)
            FieldBox.Wrap(c, FieldBox.GlyphTag, "Choose or type a reason")
            Return c
        End Function
        Private Function FieldNumeric(parent As Control, label As String, x As Integer, y As Integer, w As Integer) As NumericUpDown
            AddFieldLabel(parent, label, x, y)
            Dim n As New NumericUpDown With {.Minimum = 1, .Maximum = 1000000, .Value = 1, .Width = w, .Location = New Point(x, y + 22),
                                             .Font = Theme.AppFont(10.5F), .ThousandsSeparator = True}
            parent.Controls.Add(n)
            FieldBox.Wrap(n)
            Return n
        End Function
        Private Function FieldDate(parent As Control, label As String, x As Integer, y As Integer, w As Integer) As DateTimePicker
            AddFieldLabel(parent, label, x, y)
            ' No future dates: a stock movement cannot have happened tomorrow.
            Dim d As New DateTimePicker With {.Format = DateTimePickerFormat.Custom, .CustomFormat = "MMM d, yyyy", .Width = w,
                                              .Location = New Point(x, y + 22), .Font = Theme.AppFont(10.5F),
                                              .MaxDate = DateTime.Today.AddDays(1).AddSeconds(-1), .Value = DateTime.Now}
            parent.Controls.Add(d)
            FieldBox.Wrap(d, FieldBox.GlyphCalendar)
            Return d
        End Function
        Private Function FieldText(parent As Control, label As String, x As Integer, y As Integer, w As Integer, maxLen As Integer,
                                   Optional placeholder As String = Nothing, Optional glyph As Char = Nothing) As TextBox
            AddFieldLabel(parent, label, x, y)
            Dim t As New TextBox With {.Width = w, .Location = New Point(x, y + 22), .Font = Theme.AppFont(10.5F), .MaxLength = maxLen}
            parent.Controls.Add(t)
            FieldBox.Wrap(t, glyph, placeholder)
            Return t
        End Function

        ''' <summary>The visible field around an input (its FieldBox), or the input itself.</summary>
        Private Shared Function Outer(c As Control) As Control
            Return If(CType(FieldBox.HostOf(c), Control), c)
        End Function

        ''' <summary>Right-aligned "On hand: 12 pcs" note on the same line as the ITEM caption.</summary>
        Private Function HintLabel(parent As Control, field As Control) As Label
            Dim box = Outer(field)
            Dim l As New Label With {.AutoSize = True, .Font = Theme.AppFont(8.75F, FontStyle.Bold), .ForeColor = Theme.TextMuted,
                                     .BackColor = Color.Transparent, .Location = New Point(box.Right - 10, box.Top - 21)}
            parent.Controls.Add(l)
            l.Tag = field
            Return l
        End Function
        Private Function PreviewLabel(parent As Control, x As Integer, y As Integer) As Label
            Dim l As New Label With {.AutoSize = True, .Font = Theme.AppFont(10.0F, FontStyle.Bold), .ForeColor = Theme.TextMuted,
                                     .BackColor = Color.Transparent, .Location = New Point(x, y)}
            parent.Controls.Add(l)
            Return l
        End Function

        ''' <summary>Ctrl+Enter reviews whatever is on the current tab.</summary>
        Protected Overrides Function ProcessCmdKey(ByRef msg As Message, keyData As Keys) As Boolean
            If keyData = (Keys.Control Or Keys.Enter) AndAlso _tab >= 0 AndAlso _tab < forms.Count Then
                Dim f = forms(_tab)
                If f.IsMulti Then OnReviewMultiple(f) Else OnReviewSingle(f)
                Return True
            End If
            Return MyBase.ProcessCmdKey(msg, keyData)
        End Function

        Private Sub UpdateItemHint(hint As Label, combo As ComboBox)
            Dim it = SelectedItem(combo)
            If it Is Nothing Then hint.Text = "" : Return
            Dim have = OnHandOf(it.ItemId)
            Dim st = StockLevels.Classify(have, it.ReorderThreshold)
            hint.Text = String.Format("On hand: {0:N0} {1}  -  {2}", have, UnitOf(it), StockLevels.Label(st))
            hint.ForeColor = Theme.StatusText(st)
            hint.Left = Outer(combo).Right - hint.Width
        End Sub

        ' ================= data =================
        Private Sub LoadItemsIntoCombos()
            Dim items = ItemRepository.GetAll()
            _items = items.ToDictionary(Function(i) i.ItemId)
            RefreshStock()
            For Each f In forms
                f.CmbItem.DisplayMember = "Name"
                f.CmbItem.ValueMember = "ItemId"
                f.CmbItem.DataSource = New List(Of Item)(items)
            Next
            Dim filterList As New List(Of Item) From {New Item With {.ItemId = 0, .Name = "All items"}}
            filterList.AddRange(items)
            cmbFilterItem.DisplayMember = "Name"
            cmbFilterItem.ValueMember = "ItemId"
            cmbFilterItem.DataSource = filterList
            cmbFilterItem.SelectedIndex = 0
            RefreshAllHints()
        End Sub

        Private Sub RefreshStock()
            _onHand = InventoryService.GetOnHandByItem()
        End Sub

        Private Function OnHandOf(itemId As Integer) As Integer
            Dim v As Integer
            Return If(_onHand.TryGetValue(itemId, v), v, 0)
        End Function

        ''' <summary>
        ''' The item the user actually means. The item picker is type-to-search, so the
        ''' visible text must name the item: a half-typed or unknown name returns Nothing
        ''' (and fails validation) rather than silently using the previous selection.
        ''' </summary>
        Private Function SelectedItem(cmb As ComboBox) As Item
            If cmb.DropDownStyle <> ComboBoxStyle.DropDownList Then
                Dim typed = cmb.Text.Trim()
                If typed = "" Then Return Nothing
                If cmb.SelectedIndex < 0 OrElse Not String.Equals(cmb.GetItemText(cmb.SelectedItem), typed, StringComparison.OrdinalIgnoreCase) Then
                    Dim idx = cmb.FindStringExact(typed)
                    If idx < 0 Then Return Nothing
                    Return TryCast(cmb.Items(idx), Item)
                End If
            End If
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
