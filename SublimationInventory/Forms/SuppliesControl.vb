Imports System.Drawing
Imports System.Windows.Forms
Imports SublimationInventory.Data
Imports SublimationInventory.Models
Imports SublimationInventory.Services
Imports SublimationInventory.UI
Imports System.Drawing.Drawing2D

Namespace Forms
    Public Class SuppliesControl
        Inherits UserControl

        Private grid As DataGridView
        Private txtSearch As TextBox
        Private cmbCategoryFilter, cmbStatusFilter As ComboBox
        Private lblCount As Label
        Private chips As FlowLayoutPanel

        ''' <summary>All items with computed stock, loaded once then filtered in memory.</summary>
        Private _all As New List(Of ItemStock)()

        Public Sub New()
            Me.BackColor = Theme.ContentBg
            Me.Padding = New Padding(28, 22, 28, 22)
            Build()
            ReloadAll()
        End Sub

        Private Sub Build()
            Dim root As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 5, .BackColor = Theme.ContentBg}
            root.RowStyles.Add(New RowStyle(SizeType.Absolute, 46))    ' title
            root.RowStyles.Add(New RowStyle(SizeType.Absolute, 52))    ' action buttons
            root.RowStyles.Add(New RowStyle(SizeType.Absolute, 58))    ' filter strip
            root.RowStyles.Add(New RowStyle(SizeType.Absolute, 52))    ' stock level summary chips
            root.RowStyles.Add(New RowStyle(SizeType.Percent, 100))    ' grid
            Me.Controls.Add(root)

            root.Controls.Add(New Label With {.Text = "Supplies", .Font = Theme.AppFont(20.0F, FontStyle.Bold),
                                              .ForeColor = Theme.TextDark, .AutoSize = True}, 0, 0)

            ' ---- action buttons (left) ----
            Dim bar As New Panel With {.Dock = DockStyle.Fill, .BackColor = Theme.ContentBg}
            Dim btnAdd As New Button With {.Text = "+  Add Item", .Location = New Point(0, 8), .Width = 130}
            UiHelpers.StyleAccentButton(btnAdd)
            AddHandler btnAdd.Click, AddressOf OnAdd
            Dim btnEdit As New Button With {.Text = "Edit", .Location = New Point(140, 8), .Width = 100}
            UiHelpers.StyleSecondaryButton(btnEdit)
            AddHandler btnEdit.Click, AddressOf OnEdit
            Dim btnDelete As New Button With {.Text = "Delete", .Location = New Point(248, 8), .Width = 100}
            UiHelpers.StyleSecondaryButton(btnDelete)
            AddHandler btnDelete.Click, AddressOf OnDelete
            Dim btnRefresh As New Button With {.Text = "Refresh", .Location = New Point(356, 8), .Width = 100}
            UiHelpers.StyleSecondaryButton(btnRefresh)
            AddHandler btnRefresh.Click, Sub(s, e) ReloadAll()
            bar.Controls.AddRange(New Control() {btnAdd, btnEdit, btnDelete, btnRefresh})
            root.Controls.Add(bar, 0, 1)

            ' ---- filter strip: search + category + status + count ----
            Dim filterCard As New RoundedPanel With {.Dock = DockStyle.Fill, .FillColor = Theme.CardBg,
                                                     .BackColor = Theme.ContentBg, .Padding = New Padding(16, 0, 16, 0)}
            Dim frow As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 8, .RowCount = 1,
                                                   .BackColor = Color.Transparent}
            frow.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))        ' "Search"
            frow.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 230))   ' search box
            frow.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))        ' "Category"
            frow.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 190))   ' category combo
            frow.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))        ' "Status"
            frow.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 200))   ' status combo
            frow.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))    ' spacer
            frow.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))        ' result count
            filterCard.Controls.Add(frow)

            frow.Controls.Add(FilterLabel("Search"), 0, 0)
            txtSearch = New TextBox With {.Width = 224, .Font = Theme.AppFont(10.0F), .BorderStyle = BorderStyle.FixedSingle,
                                          .Anchor = AnchorStyles.Left, .Margin = New Padding(0, 0, 18, 0)}
            AddHandler txtSearch.TextChanged, Sub(s, e) ApplyFilters()
            frow.Controls.Add(txtSearch, 1, 0)

            frow.Controls.Add(FilterLabel("Category"), 2, 0)
            cmbCategoryFilter = New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = 184,
                                                   .Font = Theme.AppFont(10.0F), .Anchor = AnchorStyles.Left,
                                                   .Margin = New Padding(0, 0, 18, 0)}
            AddHandler cmbCategoryFilter.SelectedIndexChanged, Sub(s, e) ApplyFilters()
            frow.Controls.Add(cmbCategoryFilter, 3, 0)

            frow.Controls.Add(FilterLabel("Status"), 4, 0)
            cmbStatusFilter = New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = 194,
                                                 .Font = Theme.AppFont(10.0F), .Anchor = AnchorStyles.Left,
                                                 .Margin = New Padding(0), .MaxDropDownItems = 10}
            cmbStatusFilter.Items.Add(AllStatuses)
            cmbStatusFilter.Items.Add(NeedsReorderFilter)
            For Each st In StatusOrder
                cmbStatusFilter.Items.Add(StockLevels.Label(st))
            Next
            cmbStatusFilter.SelectedIndex = 0
            AddHandler cmbStatusFilter.SelectedIndexChanged, Sub(s, e) ApplyFilters()
            frow.Controls.Add(cmbStatusFilter, 5, 0)

            lblCount = New Label With {.ForeColor = Theme.TextMuted, .Font = Theme.AppFont(9.0F), .AutoSize = True,
                                       .Anchor = AnchorStyles.Right, .BackColor = Color.Transparent, .Margin = New Padding(0)}
            frow.Controls.Add(lblCount, 7, 0)
            root.Controls.Add(filterCard, 0, 2)

            ' ---- stock level summary: one clickable chip per level ----
            chips = New FlowLayoutPanel With {.Dock = DockStyle.Fill, .BackColor = Theme.ContentBg, .WrapContents = False,
                                              .Padding = New Padding(0, 10, 0, 0), .Margin = New Padding(0)}
            root.Controls.Add(chips, 0, 3)

            ' ---- grid ----
            Dim card As New RoundedPanel With {.Dock = DockStyle.Fill, .FillColor = Theme.CardBg, .BackColor = Theme.ContentBg, .Padding = New Padding(10)}
            grid = New DataGridView With {.Dock = DockStyle.Fill}
            UiHelpers.StyleGrid(grid)
            grid.Columns.Add("Name", "Item Name")
            grid.Columns.Add("Category", "Category")
            grid.Columns.Add("Unit", "Unit")
            grid.Columns.Add("OnHand", "On Hand")
            grid.Columns.Add("Reorder", "Reorder At")
            grid.Columns.Add("Cost", "Unit Cost")
            grid.Columns.Add("Status", "Status")
            UiHelpers.SetMinColumnWidths(grid, 180, 140, 70, 100, 116, 110, 136)
            UiHelpers.AlignRight(grid, "OnHand", "Reorder", "Cost")
            ' Fill mode splits surplus width by weight - without this the name column
            ' swallows it all and Category truncates.
            UiHelpers.SetFillWeights(grid, 26, 19, 8, 10, 10, 11, 16)
            ' Numbers stay numbers so the columns sort numerically; the grid formats them.
            grid.Columns("Cost").DefaultCellStyle.Format = UiHelpers.MoneyFormat
            grid.Columns("OnHand").DefaultCellStyle.Format = "N0"
            grid.Columns("Reorder").DefaultCellStyle.Format = "N0"
            grid.Columns("Reorder").DefaultCellStyle.NullValue = "—"   ' 0 = not set
            grid.Columns("Status").ToolTipText = "Critical, Low and High are measured against each item's reorder level (see Settings)."
            UiHelpers.UsePillColumn(grid, "Status")
            For Each c As DataGridViewColumn In grid.Columns
                c.SortMode = DataGridViewColumnSortMode.Automatic
            Next
            ' Ignore header double-clicks - they used to open whichever row was last selected.
            AddHandler grid.CellDoubleClick, Sub(s, e)
                                                 If e.RowIndex >= 0 Then OnEdit(s, e)
                                             End Sub
            card.Controls.Add(grid)
            root.Controls.Add(card, 0, 4)
        End Sub

        Private Const AllStatuses As String = "All stock levels"
        Private Const NeedsReorderFilter As String = "Needs reorder (Out/Critical/Low)"
        Private Shared ReadOnly StatusOrder As StockStatus() = {
            StockStatus.OutOfStock, StockStatus.Critical, StockStatus.Low,
            StockStatus.Normal, StockStatus.High, StockStatus.NoLevel}

        ''' <summary>Rebuilds the summary chips: count per stock level, click to filter.</summary>
        Private Sub RefreshChips()
            chips.SuspendLayout()
            For Each c As Control In chips.Controls.Cast(Of Control)().ToList()
                c.Dispose()
            Next
            chips.Controls.Clear()
            For Each st In StatusOrder
                Dim n = _all.Where(Function(s) s.Status = st).Count()
                Dim pill = Theme.StatusPill(st)
                Dim label = StockLevels.Label(st)
                Dim active = Convert.ToString(cmbStatusFilter.SelectedItem) = label
                Dim b As New Button With {.Text = String.Format("{0}   {1}", label, n), .AutoSize = True, .FlatStyle = FlatStyle.Flat,
                                          .BackColor = pill.Back, .ForeColor = pill.Fore, .Height = 32,
                                          .Font = Theme.AppFont(9.5F, FontStyle.Bold), .Cursor = Cursors.Hand,
                                          .Margin = New Padding(0, 0, 8, 0), .Padding = New Padding(8, 0, 8, 0), .TabStop = False}
                b.FlatAppearance.BorderSize = If(active, 2, 0)
                b.FlatAppearance.BorderColor = pill.Fore
                b.FlatAppearance.MouseOverBackColor = Theme.Shift(pill.Back, -0.06F)
                AddHandler b.Click, Sub()
                                        ' Clicking the active chip again clears the filter. Deferred, because
                                        ' re-filtering rebuilds (disposes) the very chip being clicked.
                                        Dim target = If(active, AllStatuses, label)
                                        Me.BeginInvoke(New Action(Sub() cmbStatusFilter.SelectedItem = target))
                                    End Sub
                chips.Controls.Add(b)
            Next
            Dim guide As New Label With {.AutoSize = True, .ForeColor = Theme.TextMuted, .Font = Theme.AppFont(9.0F),
                                         .Margin = New Padding(8, 8, 0, 0),
                                         .Text = String.Format("Critical: {0}% of reorder level or less  |  High: over {1:0.#}x",
                                                               AppSettings.CriticalPercent, AppSettings.HighMultiplier)}
            chips.Controls.Add(guide)
            chips.ResumeLayout()
        End Sub

        Private Function FilterLabel(text As String) As Label
            Return New Label With {.Text = text, .ForeColor = Theme.TextMuted, .AutoSize = True,
                                   .Anchor = AnchorStyles.Left, .Margin = New Padding(0, 0, 8, 0),
                                   .BackColor = Color.Transparent}
        End Function

        ''' <summary>Re-reads from the database, then re-applies the current filters.</summary>
        Private Sub ReloadAll()
            _all = InventoryService.GetItemsWithStock()   ' shared computed on-hand
            RefreshCategoryList()
            ApplyFilters()
        End Sub

        ''' <summary>Rebuilds the category dropdown from the data, keeping the current pick if it still exists.</summary>
        Private Sub RefreshCategoryList()
            Dim previous = Convert.ToString(cmbCategoryFilter.SelectedItem)
            Dim cats = _all.Select(Function(s) If(String.IsNullOrWhiteSpace(s.Item.Category), "Uncategorised", s.Item.Category)).
                            Distinct().OrderBy(Function(c) c).ToList()
            cmbCategoryFilter.BeginUpdate()
            cmbCategoryFilter.Items.Clear()
            cmbCategoryFilter.Items.Add("All categories")
            For Each c In cats
                cmbCategoryFilter.Items.Add(c)
            Next
            Dim idx = If(String.IsNullOrEmpty(previous), 0, cmbCategoryFilter.Items.IndexOf(previous))
            cmbCategoryFilter.SelectedIndex = If(idx >= 0, idx, 0)
            cmbCategoryFilter.EndUpdate()
        End Sub

        ''' <summary>Filters in memory - the item list is small, so re-querying per keystroke would be wasteful.</summary>
        Private Sub ApplyFilters()
            If grid Is Nothing Then Return

            Dim term = If(txtSearch Is Nothing, "", txtSearch.Text.Trim())
            Dim cat = Convert.ToString(cmbCategoryFilter.SelectedItem)
            Dim status = Convert.ToString(cmbStatusFilter.SelectedItem)

            Dim view = _all.AsEnumerable()

            If term <> "" Then
                view = view.Where(Function(s)
                                      Return (s.Item.Name IsNot Nothing AndAlso s.Item.Name.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0) OrElse
                                             (s.Item.Category IsNot Nothing AndAlso s.Item.Category.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0) OrElse
                                             (s.Item.Unit IsNot Nothing AndAlso s.Item.Unit.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0)
                                  End Function)
            End If

            If Not String.IsNullOrEmpty(cat) AndAlso cat <> "All categories" Then
                view = view.Where(Function(s) If(String.IsNullOrWhiteSpace(s.Item.Category), "Uncategorised", s.Item.Category) = cat)
            End If

            If status = NeedsReorderFilter Then
                view = view.Where(Function(s) StockLevels.NeedsReorder(s.Status))
            ElseIf Not String.IsNullOrEmpty(status) AndAlso status <> AllStatuses Then
                view = view.Where(Function(s) StockLevels.Label(s.Status) = status)
            End If

            ' Most urgent first by default; clicking a header re-sorts.
            Dim rows = view.OrderBy(Function(s) CInt(s.Status)).ThenBy(Function(s) s.Item.Name).ToList()

            grid.Rows.Clear()
            For Each s In rows
                ' Reorder level 0 means "not set" - a null cell shows the column's "—" rather than a misleading 0.
                Dim reorder As Object = If(s.Item.ReorderThreshold > 0, CObj(s.Item.ReorderThreshold), Nothing)
                Dim st = s.Status
                Dim idx = grid.Rows.Add(s.Item.Name, s.Item.Category, s.Item.Unit, s.OnHand,
                                        reorder, s.Item.UnitCost, StockLevels.Label(st))
                Dim row = grid.Rows(idx)
                row.Tag = s.Item.ItemId
                UiHelpers.SetPill(row, "Status", Theme.StatusPill(st))
                row.Cells("Status").ToolTipText = StatusExplanation(s)
                ' On-hand figure takes the level's colour so the number itself signals urgency.
                If st <> StockStatus.Normal AndAlso st <> StockStatus.NoLevel Then
                    row.Cells("OnHand").Style.ForeColor = Theme.StatusText(st)
                    row.Cells("OnHand").Style.Font = Theme.AppFont(10.5F, FontStyle.Bold)
                End If
            Next
            RefreshChips()

            lblCount.Text = If(rows.Count = _all.Count,
                               String.Format("{0} item(s)", _all.Count),
                               String.Format("{0} of {1} item(s)", rows.Count, _all.Count))

            UiHelpers.ShowEmptyMessage(grid, If(_all.Count = 0,
                                                "No supplies yet - use Add Item to create one.",
                                                "No items match these filters."))
        End Sub

        ''' <summary>Hover text that spells out why an item has its level.</summary>
        Private Function StatusExplanation(s As ItemStock) As String
            Dim r = s.Item.ReorderThreshold
            Select Case s.Status
                Case StockStatus.OutOfStock : Return "Nothing on hand."
                Case StockStatus.NoLevel : Return "No reorder level set - edit the item to enable Low/Critical/High."
                Case StockStatus.Critical
                    Return String.Format("{0} on hand, at or below {1} ({2}% of reorder level {3}).", s.OnHand,
                                         StockLevels.CriticalLimit(r, AppSettings.CriticalPercent), AppSettings.CriticalPercent, r)
                Case StockStatus.Low : Return String.Format("{0} on hand, at or below reorder level {1}.", s.OnHand, r)
                Case StockStatus.High
                    Return String.Format("{0} on hand, above {1} ({2:0.#}x reorder level {3}).", s.OnHand,
                                         StockLevels.HighLimit(r, AppSettings.HighMultiplier), AppSettings.HighMultiplier, r)
                Case Else
                    Return String.Format("{0} on hand, between reorder level {1} and {2}.", s.OnHand, r,
                                         StockLevels.HighLimit(r, AppSettings.HighMultiplier))
            End Select
        End Function

        Private Function SelectedItemId() As Integer
            If grid.CurrentRow Is Nothing OrElse grid.CurrentRow.Tag Is Nothing Then Return 0
            Return Convert.ToInt32(grid.CurrentRow.Tag)
        End Function

        Private Function ExistingCategories() As List(Of String)
            Return _all.Select(Function(s) s.Item.Category).Where(Function(c) Not String.IsNullOrWhiteSpace(c)).
                        Distinct(StringComparer.OrdinalIgnoreCase).ToList()
        End Function

        Private Sub OnAdd(sender As Object, e As EventArgs)
            Using dlg As New ItemEditDialog(Nothing, _all.Select(Function(s) s.Item).ToList(), ExistingCategories())
                If dlg.ShowDialog(Me.FindForm()) = DialogResult.OK Then
                    ItemRepository.Insert(dlg.Result)
                    ReloadAll()
                    Toast.Notify(Me, ModalKind.Success, "Item added", String.Format("""{0}"" was added to your supplies.", dlg.Result.Name))
                End If
            End Using
        End Sub

        Private Sub OnEdit(sender As Object, e As EventArgs)
            Dim id = SelectedItemId()
            If id = 0 Then Toast.Notify(Me, ModalKind.Info, "Select an item", "Click a row in the list first, then Edit.") : Return
            Dim item = ItemRepository.GetById(id)
            If item Is Nothing Then Return
            Using dlg As New ItemEditDialog(item, _all.Select(Function(s) s.Item).ToList(), ExistingCategories())
                If dlg.ShowDialog(Me.FindForm()) = DialogResult.OK Then
                    ItemRepository.Update(dlg.Result)
                    ReloadAll()
                    Toast.Notify(Me, ModalKind.Success, "Item updated", String.Format("Changes to ""{0}"" were saved.", dlg.Result.Name))
                End If
            End Using
        End Sub

        Private Sub OnDelete(sender As Object, e As EventArgs)
            Dim id = SelectedItemId()
            If id = 0 Then Toast.Notify(Me, ModalKind.Info, "Select an item", "Click a row in the list first, then Delete.") : Return
            Dim item = ItemRepository.GetById(id)
            If item Is Nothing Then Return

            If Not AppModal.Confirm(Me, "Delete item?",
                    $"""{item.Name}"" will be permanently removed from your supplies. This can't be undone.",
                    "Delete", danger:=True) Then Return

            If Not ItemRepository.Delete(id) Then
                AppModal.Warn(Me, "This item has stock transactions and cannot be deleted (its history must stay intact).", "Cannot delete")
                Return
            End If
            ReloadAll()
            Toast.Notify(Me, ModalKind.Success, "Item deleted", String.Format("""{0}"" was removed.", item.Name))
        End Sub

        Private Sub InitializeComponent()
            Me.SuspendLayout()
            Me.Name = "SuppliesControl"
            Me.ResumeLayout(False)
        End Sub

    End Class

    ''' <summary>Modal add/edit dialog for a single item — custom-chromed, draggable, rounded.</summary>
    Public Class ItemEditDialog
        Inherits Form

        Public Property Result As Item
        Private ReadOnly _editing As Item
        Private txtName As TextBox
        Private cmbCategory, cmbUnit As ComboBox
        Private numReorder As NumericUpDown
        Private numCost As NumericUpDown
        Private ReadOnly _others As List(Of Item)
        Private ReadOnly _categories As List(Of String)
        Private ReadOnly validator As New InlineValidator()

        Private _drag As Boolean
        Private _dragStartScreen As Point
        Private _formStart As Point

        ' allItems / categories feed the duplicate-name check and the category list.
        Public Sub New(existing As Item, Optional allItems As List(Of Item) = Nothing, Optional categories As List(Of String) = Nothing)
            _editing = existing
            _others = If(allItems, New List(Of Item)()).Where(Function(i) existing Is Nothing OrElse i.ItemId <> existing.ItemId).ToList()
            _categories = If(categories, New List(Of String)())
            Build()
            If existing IsNot Nothing Then LoadExisting(existing)
        End Sub

        Private Sub Build()
            Me.StartPosition = FormStartPosition.CenterParent
            Me.FormBorderStyle = FormBorderStyle.None
            Me.MaximizeBox = False
            Me.MinimizeBox = False
            Me.ClientSize = New Size(440, 482)
            Me.BackColor = Theme.CardBg
            Me.Font = Theme.AppFont(10.0F)
            SetStyle(ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer, True)

            ' ---------- Header ----------
            Dim header As New Panel With {.Dock = DockStyle.Top, .Height = 70, .BackColor = Theme.SidebarBg}
            AddHandler header.Paint, Sub(s, e)
                                         Using b As New SolidBrush(Theme.Accent)   ' gold accent strip
                                             e.Graphics.FillRectangle(b, 0, header.Height - 3, header.Width, 3)
                                         End Using
                                     End Sub
            AddHandler header.MouseDown, AddressOf DragDown
            AddHandler header.MouseMove, AddressOf DragMove
            AddHandler header.MouseUp, Sub(s, e) _drag = False
            Me.Controls.Add(header)

            Dim title As New Label With {.Text = If(_editing Is Nothing, "Add Item", "Edit Item"),
                                         .ForeColor = Color.White, .Font = Theme.AppFont(15.0F, FontStyle.Bold),
                                         .AutoSize = True, .BackColor = Color.Transparent, .Location = New Point(24, 13)}
            Dim subtitle As New Label With {.Text = If(_editing Is Nothing, "Create a new supply item", "Update this supply item"),
                                            .ForeColor = Theme.TextOnNavy, .Font = Theme.AppFont(9.0F),
                                            .AutoSize = True, .BackColor = Color.Transparent, .Location = New Point(24, 41)}
            AddHandler title.MouseDown, AddressOf DragDown
            AddHandler title.MouseMove, AddressOf DragMove
            AddHandler title.MouseUp, Sub(s, e) _drag = False
            header.Controls.Add(title)
            header.Controls.Add(subtitle)

            Dim btnClose As New Button With {.Text = "✕", .FlatStyle = FlatStyle.Flat, .ForeColor = Color.White,
                                             .Size = New Size(34, 30), .Location = New Point(Me.ClientSize.Width - 46, 16),
                                             .BackColor = Theme.SidebarBg, .Font = Theme.AppFont(11.0F), .Cursor = Cursors.Hand,
                                             .DialogResult = DialogResult.Cancel, .TabStop = False,
                                             .Anchor = AnchorStyles.Top Or AnchorStyles.Right}
            btnClose.FlatAppearance.BorderSize = 0
            btnClose.FlatAppearance.MouseOverBackColor = Theme.SidebarBgDarker
            header.Controls.Add(btnClose)

            ' ---------- Body ----------
            Dim y = 92
            AddLabel("ITEM NAME", 24, y) : y += 21
            txtName = New TextBox With {.Location = New Point(24, y), .Width = 392, .BorderStyle = BorderStyle.FixedSingle, .Font = Theme.AppFont(10.5F), .MaxLength = 100}
            StyleField(txtName) : Me.Controls.Add(txtName) : y += 52

            AddLabel("CATEGORY", 24, y) : y += 21
            cmbCategory = New ComboBox With {.Location = New Point(24, y), .Width = 392, .Font = Theme.AppFont(10.5F), .FlatStyle = FlatStyle.Flat, .DropDownStyle = ComboBoxStyle.DropDown, .MaxLength = 50}
            ' Categories already in use come first, so new items reuse the same spelling.
            Dim cats = _categories.Concat({"Blank Shirt", "Blank Bag", "Ink", "Transfer Paper", "Mug Blank", "Other"}).
                                   Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(Function(c) c).ToArray()
            cmbCategory.Items.AddRange(cats)
            StyleField(cmbCategory) : Me.Controls.Add(cmbCategory) : y += 52

            AddLabel("UNIT", 24, y) : y += 21
            cmbUnit = New ComboBox With {.Location = New Point(24, y), .Width = 186, .Font = Theme.AppFont(10.5F), .FlatStyle = FlatStyle.Flat, .DropDownStyle = ComboBoxStyle.DropDown, .MaxLength = 20}
            cmbUnit.Items.AddRange(New Object() {"pcs", "roll", "liter", "ml", "box", "set", "pack", "ream"})
            StyleField(cmbUnit) : Me.Controls.Add(cmbUnit) : y += 52

            AddLabel("REORDER LEVEL", 24, y)
            AddLabel("UNIT COST (" & UiHelpers.Peso & ")", 230, y) : y += 21
            numReorder = New NumericUpDown With {.Location = New Point(24, y), .Width = 186, .Minimum = 0, .Maximum = 1000000, .Font = Theme.AppFont(10.5F), .BorderStyle = BorderStyle.FixedSingle}
            numCost = New NumericUpDown With {.Location = New Point(230, y), .Width = 186, .Minimum = 0, .Maximum = 1000000, .DecimalPlaces = 2, .Increment = 0.25D, .Font = Theme.AppFont(10.5F), .BorderStyle = BorderStyle.FixedSingle}
            StyleField(numReorder) : StyleField(numCost)
            Me.Controls.Add(numReorder) : Me.Controls.Add(numCost)
            Me.Controls.Add(New Label With {.Text = "0 = no low-stock alerts for this item", .AutoSize = True, .ForeColor = Theme.TextMuted,
                                            .Font = Theme.AppFont(8.5F), .Location = New Point(24, numReorder.Bottom + 4)})

            ' ---------- Footer ----------
            Dim footer As New Panel With {.Dock = DockStyle.Bottom, .Height = 64, .BackColor = Theme.CardBg}
            AddHandler footer.Paint, Sub(s, e)
                                         Using p As New Pen(Theme.BorderStrong, 1.5F)
                                             e.Graphics.DrawLine(p, 0, 0, footer.Width, 0)
                                         End Using
                                     End Sub
            Dim btnOk As New Button With {.Text = "Save", .Size = New Size(100, 38), .Location = New Point(208, 13), .Anchor = AnchorStyles.Top Or AnchorStyles.Right}
            UiHelpers.StyleAccentButton(btnOk)
            AddHandler btnOk.Click, AddressOf OnSave
            Dim btnCancel As New Button With {.Text = "Cancel", .Size = New Size(92, 38), .Location = New Point(316, 13), .DialogResult = DialogResult.Cancel, .Anchor = AnchorStyles.Top Or AnchorStyles.Right}
            UiHelpers.StyleSecondaryButton(btnCancel)
            footer.Controls.Add(btnOk)
            footer.Controls.Add(btnCancel)
            Me.Controls.Add(footer)

            Me.AcceptButton = btnOk
            Me.CancelButton = btnCancel
        End Sub

        Private Sub AddLabel(text As String, x As Integer, y As Integer)
            Me.Controls.Add(New Label With {.Text = text, .AutoSize = True, .ForeColor = Theme.TextMuted,
                                            .Font = Theme.AppFont(8.0F, FontStyle.Bold), .Location = New Point(x, y)})
        End Sub

        ' Subtle focus feedback so fields feel alive.
        Private Sub StyleField(c As Control)
            c.BackColor = Theme.CardBg
            AddHandler c.Enter, Sub() c.BackColor = Theme.Shift(Theme.Accent, 0.86F)
            AddHandler c.Leave, Sub() c.BackColor = Theme.CardBg
        End Sub

        Private Sub DragDown(s As Object, e As MouseEventArgs)
            If e.Button = MouseButtons.Left Then
                _drag = True
                _dragStartScreen = Cursor.Position
                _formStart = Me.Location
            End If
        End Sub

        Private Sub DragMove(s As Object, e As MouseEventArgs)
            If _drag Then
                Me.Location = New Point(_formStart.X + (Cursor.Position.X - _dragStartScreen.X),
                                        _formStart.Y + (Cursor.Position.Y - _dragStartScreen.Y))
            End If
        End Sub

        Protected Overrides Sub OnLoad(e As EventArgs)
            MyBase.OnLoad(e)
            Using path = Theme.RoundedRect(New Rectangle(0, 0, Width, Height), 14)
                Me.Region = New Region(path)
            End Using
        End Sub

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            MyBase.OnPaint(e)
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias
            Using p As New Pen(Theme.BorderColor)
                Using path = Theme.RoundedRect(New Rectangle(0, 0, Width - 1, Height - 1), 14)
                    e.Graphics.DrawPath(p, path)
                End Using
            End Using
        End Sub

        Private Sub LoadExisting(item As Item)
            txtName.Text = item.Name
            cmbCategory.Text = item.Category
            cmbUnit.Text = item.Unit
            numReorder.Value = Math.Max(0, item.ReorderThreshold)
            numCost.Value = item.UnitCost
        End Sub

        Private Sub OnSave(sender As Object, e As EventArgs)
            validator.ClearAll()
            Dim name = txtName.Text.Trim()
            If name = "" Then
                validator.SetError(txtName, "Item name is required.")
            ElseIf _others.Any(Function(i) String.Equals(i.Name.Trim(), name, StringComparison.OrdinalIgnoreCase)) Then
                validator.SetError(txtName, "An item with this name already exists.")
            End If
            If cmbUnit.Text.Trim() = "" Then validator.SetError(cmbUnit, "Enter a unit, e.g. pcs.")
            If validator.HasErrors Then
                validator.FocusFirst()
                Return
            End If
            Result = New Item With {
                .ItemId = If(_editing IsNot Nothing, _editing.ItemId, 0),
                .Name = txtName.Text.Trim(),
                .Category = cmbCategory.Text.Trim(),
                .Unit = cmbUnit.Text.Trim(),
                .ReorderThreshold = CInt(numReorder.Value),
                .UnitCost = numCost.Value}
            Me.DialogResult = DialogResult.OK
            Me.Close()
        End Sub
    End Class
End Namespace
