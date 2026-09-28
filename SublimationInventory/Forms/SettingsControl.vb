Imports System.Drawing
Imports System.Windows.Forms
Imports MySql.Data.MySqlClient
Imports SublimationInventory.Data
Imports SublimationInventory.Models
Imports SublimationInventory.Services
Imports SublimationInventory.UI

Namespace Forms
    ''' <summary>
    ''' System settings: business details printed on reports, the thresholds that
    ''' grade stock levels, the logged-in account, and a one-click database backup.
    ''' </summary>
    Public Class SettingsControl
        Inherits UserControl

        ''' <summary>Raised after the display name changes, so the sidebar can refresh.</summary>
        Public Event ProfileChanged(user As User)

        Private _user As User
        Private ReadOnly validator As New InlineValidator()

        Private txtBizName, txtBizAddress, txtBizContact As TextBox
        Private numCritical, numHigh As NumericUpDown
        Private lblRulesExample As Label
        Private txtFullName, txtCurrentPw, txtNewPw, txtConfirmPw As TextBox
        Private lblLastBackup As Label

        Private page As Panel

        ''' <summary>Test hook: when set, the backup writes here instead of asking for a file.</summary>
        Friend Shared BackupPathOverride As String

        Public Sub New(user As User)
            _user = user
            Me.BackColor = Theme.ContentBg
            Me.Padding = New Padding(28, 22, 28, 22)
            AppSettings.Reload()
            Build()
            LoadValues()
        End Sub

        Private Sub Build()
            page = New Panel With {.Dock = DockStyle.Fill, .AutoScroll = True, .BackColor = Theme.ContentBg}
            Me.Controls.Add(page)

            ' Underline tabs - one section at a time instead of a wall of boxes.
            Dim strip As New Panel With {.Dock = DockStyle.Top, .Height = 46, .BackColor = Theme.ContentBg}
            AddHandler strip.Paint, Sub(s, e)
                                        Using p As New Pen(Theme.BorderStrong)
                                            e.Graphics.DrawLine(p, 0, strip.Height - 1, strip.Width, strip.Height - 1)
                                        End Using
                                    End Sub
            Me.Controls.Add(strip)

            Dim title As New Panel With {.Dock = DockStyle.Top, .Height = 64, .BackColor = Theme.ContentBg}
            title.Controls.Add(New Label With {.Text = "Settings", .Font = Theme.AppFont(20.0F, FontStyle.Bold),
                                               .ForeColor = Theme.TextDark, .AutoSize = True, .Location = New Point(0, 0)})
            title.Controls.Add(New Label With {.Text = "Changes apply as soon as you save each section.",
                                               .Font = Theme.AppFont(10.0F), .ForeColor = Theme.TextMuted, .AutoSize = True, .Location = New Point(2, 38)})
            Me.Controls.Add(title)

            Dim sections = {Tuple.Create("Business Profile", BuildBusinessCard()),
                            Tuple.Create("Stock Level Rules", BuildRulesCard()),
                            Tuple.Create("My Account", BuildAccountCard()),
                            Tuple.Create("Database Backup", BuildBackupCard())}
            Dim x = 0
            For i = 0 To sections.Length - 1
                Dim idx = i
                Dim w = TextRenderer.MeasureText(sections(i).Item1, Theme.AppFont(11.0F, FontStyle.Bold)).Width + 28
                Dim b As New Button With {.Text = sections(i).Item1, .FlatStyle = FlatStyle.Flat, .Location = New Point(x, 6),
                                          .Size = New Size(w, 36), .Font = Theme.AppFont(11.0F), .BackColor = Theme.ContentBg,
                                          .ForeColor = Theme.TextMuted, .Cursor = Cursors.Hand, .TabStop = False}
                b.FlatAppearance.BorderSize = 0
                b.FlatAppearance.MouseOverBackColor = Theme.ContentBg
                b.FlatAppearance.MouseDownBackColor = Theme.ContentBg
                AddHandler b.Click, Sub() SelectTab(idx)
                strip.Controls.Add(b)
                tabBtns.Add(b)
                x += w + 6

                Dim card As Control = sections(i).Item2
                card.Visible = False
                page.Controls.Add(card)
                cards.Add(card)
            Next
            indicator = New Panel With {.Height = 3, .BackColor = Theme.Accent}
            strip.Controls.Add(indicator)
            indicator.BringToFront()

            AddHandler page.Resize, Sub() LayoutCards()
            SelectTab(0)
        End Sub

        Private ReadOnly tabBtns As New List(Of Button)()
        Private ReadOnly cards As New List(Of Control)()
        Private indicator As Panel

        Private Sub SelectTab(idx As Integer)
            validator.ClearAll()
            For i = 0 To cards.Count - 1
                cards(i).Visible = (i = idx)
                tabBtns(i).ForeColor = If(i = idx, Theme.AccentDeep, Theme.TextMuted)
                tabBtns(i).Font = Theme.AppFont(11.0F, If(i = idx, FontStyle.Bold, FontStyle.Regular))
            Next
            indicator.SetBounds(tabBtns(idx).Left, indicator.Parent.Height - 3, tabBtns(idx).Width, 3)
            LayoutCards()
        End Sub

        ''' <summary>The open section sits at a comfortable reading width, not stretched edge to edge.</summary>
        Private Sub LayoutCards()
            Dim w = Math.Max(420, Math.Min(760, page.ClientSize.Width - 6))
            Dim scroll = page.AutoScrollPosition
            For Each c In cards
                c.SetBounds(scroll.X, 18 + scroll.Y, w, c.Height)
            Next
        End Sub

        Private Function SectionCard(title As String, subtitle As String, height As Integer) As RoundedPanel
            Dim card As New RoundedPanel With {.Height = height, .FillColor = Theme.CardBg, .BackColor = Theme.ContentBg, .AccentStrip = True}
            card.Controls.Add(New Label With {.Text = title, .Font = Theme.AppFont(13.0F, FontStyle.Bold), .ForeColor = Theme.TextDark,
                                              .AutoSize = True, .Location = New Point(22, 18), .BackColor = Theme.CardBg})
            card.Controls.Add(New Label With {.Text = subtitle, .Font = Theme.AppFont(9.5F), .ForeColor = Theme.TextMuted,
                                              .AutoSize = True, .Location = New Point(23, 46), .BackColor = Theme.CardBg})
            Return card
        End Function

        Private Function Field(card As Control, label As String, y As Integer, Optional maxLen As Integer = 100,
                               Optional password As Boolean = False) As TextBox
            card.Controls.Add(New Label With {.Text = label, .AutoSize = True, .ForeColor = Theme.TextMuted, .BackColor = Theme.CardBg,
                                              .Font = Theme.AppFont(8.5F, FontStyle.Bold), .Location = New Point(24, y)})
            Dim t As New TextBox With {.Location = New Point(24, y + 21), .Width = 360, .Font = Theme.AppFont(10.5F),
                                       .BorderStyle = BorderStyle.FixedSingle, .MaxLength = maxLen, .BackColor = Theme.CardBg,
                                       .Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right}
            AddHandler card.Resize, Sub() t.Width = Math.Max(200, card.Width - 52)
            card.Controls.Add(t)
            If password Then PasswordToggle.Attach(t)
            Return t
        End Function

        Private Function SaveButton(card As Control, text As String, y As Integer, handler As EventHandler) As Button
            Dim b As New Button With {.Text = text, .Location = New Point(24, y), .AutoSize = False, .Width = 170}
            UiHelpers.StyleAccentButton(b)
            AddHandler b.Click, handler
            card.Controls.Add(b)
            Return b
        End Function

        ' ================= Business profile =================
        Private Function BuildBusinessCard() As Control
            Dim card = SectionCard("Business Profile", "Printed at the top of every report.", 340)
            txtBizName = Field(card, "BUSINESS NAME", 80, 100)
            txtBizAddress = Field(card, "ADDRESS", 146, 200)
            txtBizContact = Field(card, "CONTACT NUMBER / EMAIL", 212, 100)
            SaveButton(card, "Save Business Profile", 278, AddressOf OnSaveBusiness).Width = 200
            Return card
        End Function

        Private Sub OnSaveBusiness(sender As Object, e As EventArgs)
            validator.ClearAll()
            If txtBizName.Text.Trim() = "" Then
                validator.SetError(txtBizName, "The business name is required.")
                validator.FocusFirst()
                Return
            End If
            AppSettings.SetText(AppSettings.KeyBusinessName, txtBizName.Text.Trim())
            AppSettings.SetText(AppSettings.KeyBusinessAddress, txtBizAddress.Text.Trim())
            AppSettings.SetText(AppSettings.KeyBusinessContact, txtBizContact.Text.Trim())
            Toast.Notify(Me, ModalKind.Success, "Business profile saved", "Printed reports will use these details.")
        End Sub

        ' ================= Stock level rules =================
        Private Function BuildRulesCard() As Control
            Dim card = SectionCard("Stock Level Rules", "How Supplies, Reports and the Dashboard grade each item.", 340)
            card.Controls.Add(New Label With {.Text = "CRITICAL WHEN STOCK IS AT OR BELOW", .AutoSize = True, .ForeColor = Theme.TextMuted,
                                              .BackColor = Theme.CardBg, .Font = Theme.AppFont(8.5F, FontStyle.Bold), .Location = New Point(24, 80)})
            numCritical = New NumericUpDown With {.Location = New Point(24, 101), .Width = 90, .Minimum = 10, .Maximum = 90, .Increment = 5,
                                                  .Font = Theme.AppFont(10.5F), .BorderStyle = BorderStyle.FixedSingle, .BackColor = Theme.CardBg}
            card.Controls.Add(numCritical)
            card.Controls.Add(New Label With {.Text = "% of the item's reorder level", .AutoSize = True, .ForeColor = Theme.TextDark,
                                              .BackColor = Theme.CardBg, .Location = New Point(122, 104)})

            card.Controls.Add(New Label With {.Text = "HIGH STOCK WHEN ON HAND IS ABOVE", .AutoSize = True, .ForeColor = Theme.TextMuted,
                                              .BackColor = Theme.CardBg, .Font = Theme.AppFont(8.5F, FontStyle.Bold), .Location = New Point(24, 146)})
            numHigh = New NumericUpDown With {.Location = New Point(24, 167), .Width = 90, .Minimum = 1.5D, .Maximum = 10D, .DecimalPlaces = 1,
                                              .Increment = 0.5D, .Font = Theme.AppFont(10.5F), .BorderStyle = BorderStyle.FixedSingle, .BackColor = Theme.CardBg}
            card.Controls.Add(numHigh)
            card.Controls.Add(New Label With {.Text = "x the item's reorder level", .AutoSize = True, .ForeColor = Theme.TextDark,
                                              .BackColor = Theme.CardBg, .Location = New Point(122, 170)})

            lblRulesExample = New Label With {.AutoSize = True, .ForeColor = Theme.TextMuted, .BackColor = Theme.CardBg,
                                              .Font = Theme.AppFont(9.25F), .Location = New Point(24, 212)}
            card.Controls.Add(lblRulesExample)
            AddHandler numCritical.ValueChanged, Sub() UpdateRulesExample()
            AddHandler numHigh.ValueChanged, Sub() UpdateRulesExample()

            SaveButton(card, "Save Rules", 262, AddressOf OnSaveRules)
            Dim reset As New LinkLabel With {.Text = "Reset to defaults", .AutoSize = True, .Location = New Point(210, 273),
                                             .BackColor = Theme.CardBg, .LinkColor = Theme.AccentDeep, .ActiveLinkColor = Theme.AccentDeep}
            AddHandler reset.LinkClicked, Sub()
                                              numCritical.Value = AppSettings.DefaultCriticalPercent
                                              numHigh.Value = AppSettings.DefaultHighMultiplier
                                          End Sub
            card.Controls.Add(reset)
            Return card
        End Function

        ''' <summary>Worked example so the percentages mean something concrete.</summary>
        Private Sub UpdateRulesExample()
            Const R As Integer = 20
            Dim crit = StockLevels.CriticalLimit(R, CInt(numCritical.Value))
            Dim high = StockLevels.HighLimit(R, numHigh.Value)
            lblRulesExample.Text = String.Format("Example, reorder level {0}:" & vbCrLf &
                                                 "Out of Stock 0   |   Critical 1-{1}   |   Low {2}-{0}   |   Normal {3}-{4}   |   High {5}+",
                                                 R, crit, crit + 1, R + 1, high, high + 1)
        End Sub

        Private Sub OnSaveRules(sender As Object, e As EventArgs)
            AppSettings.CriticalPercent = CInt(numCritical.Value)
            AppSettings.HighMultiplier = numHigh.Value
            Toast.Notify(Me, ModalKind.Success, "Stock level rules saved",
                         String.Format("Critical at or below {0}%, High above {1:0.#}x the reorder level.", AppSettings.CriticalPercent, AppSettings.HighMultiplier))
        End Sub

        ' ================= Account =================
        Private Function BuildAccountCard() As Control
            Dim card = SectionCard("My Account", "Logged in as " & _user.Username & ".", 506)
            txtFullName = Field(card, "DISPLAY NAME", 80, 100)
            SaveButton(card, "Save Name", 138, AddressOf OnSaveName)

            Dim sep As New Panel With {.Location = New Point(24, 194), .Height = 1, .Width = 360, .BackColor = Theme.BorderColor,
                                       .Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right}
            AddHandler card.Resize, Sub() sep.Width = Math.Max(200, card.Width - 52)
            card.Controls.Add(sep)
            card.Controls.Add(New Label With {.Text = "Change password", .Font = Theme.AppFont(11.0F, FontStyle.Bold), .ForeColor = Theme.TextDark,
                                              .AutoSize = True, .Location = New Point(22, 206), .BackColor = Theme.CardBg})
            ' 66px per field leaves room for an error message under each box.
            txtCurrentPw = Field(card, "CURRENT PASSWORD", 238, 100, True)
            txtNewPw = Field(card, "NEW PASSWORD (AT LEAST 4 CHARACTERS)", 304, 100, True)
            txtConfirmPw = Field(card, "CONFIRM NEW PASSWORD", 370, 100, True)
            SaveButton(card, "Change Password", 444, AddressOf OnChangePassword)
            Return card
        End Function

        Private Sub OnSaveName(sender As Object, e As EventArgs)
            validator.ClearAll()
            Dim name = txtFullName.Text.Trim()
            If name = "" Then
                validator.SetError(txtFullName, "Enter the name to show in the sidebar.")
                Return
            End If
            UserRepository.UpdateFullName(_user.UserId, name)
            _user.FullName = name
            RaiseEvent ProfileChanged(_user)
            Toast.Notify(Me, ModalKind.Success, "Name saved", "The sidebar now shows " & name & ".")
        End Sub

        Private Sub OnChangePassword(sender As Object, e As EventArgs)
            validator.ClearAll()
            Dim fresh = UserRepository.GetById(_user.UserId)
            If txtCurrentPw.Text = "" Then
                validator.SetError(txtCurrentPw, "Enter your current password.")
            ElseIf fresh Is Nothing OrElse Not AuthService.VerifyPassword(txtCurrentPw.Text, fresh.PasswordHash) Then
                validator.SetError(txtCurrentPw, "Current password is incorrect.")
            End If
            If txtNewPw.Text.Length < 4 Then
                validator.SetError(txtNewPw, "Use at least 4 characters.")
            ElseIf txtNewPw.Text = txtCurrentPw.Text Then
                validator.SetError(txtNewPw, "The new password must be different.")
            End If
            If txtConfirmPw.Text <> txtNewPw.Text Then validator.SetError(txtConfirmPw, "Passwords do not match.")
            If validator.HasErrors Then
                validator.FocusFirst()
                Return
            End If

            Dim hash = AuthService.HashPassword(txtNewPw.Text)
            UserRepository.UpdatePasswordHash(_user.UserId, hash)
            _user.PasswordHash = hash
            txtCurrentPw.Clear() : txtNewPw.Clear() : txtConfirmPw.Clear()
            validator.ClearAll()
            Toast.Notify(Me, ModalKind.Success, "Password changed", "Use the new password the next time you log in.")
        End Sub

        ' ================= Backup =================
        Private Function BuildBackupCard() As Control
            Dim card = SectionCard("Database Backup", "Save a full copy of all items, transactions and settings.", 190)
            Dim cs As New MySqlConnectionStringBuilder(Database.ConnectionString)
            card.Controls.Add(New Label With {.Text = String.Format("Database: {0} on {1}:{2}", cs.Database, cs.Server, cs.Port),
                                              .AutoSize = True, .ForeColor = Theme.TextDark, .BackColor = Theme.CardBg, .Location = New Point(24, 80)})
            lblLastBackup = New Label With {.AutoSize = True, .ForeColor = Theme.TextMuted, .BackColor = Theme.CardBg, .Location = New Point(24, 104)}
            card.Controls.Add(lblLastBackup)
            SaveButton(card, "Back Up Now", 132, AddressOf OnBackup)
            Return card
        End Function

        Private Sub OnBackup(sender As Object, e As EventArgs)
            Dim target = BackupPathOverride
            If target Is Nothing Then
                Using sfd As New SaveFileDialog With {.Filter = "SQL backup (*.sql)|*.sql",
                                                      .FileName = "backup_" & DateTime.Now.ToString("yyyy-MM-dd") & ".sql"}
                    If sfd.ShowDialog(Me.FindForm()) <> DialogResult.OK Then Return
                    target = sfd.FileName
                End Using
            End If

            Dim err As String = Nothing
            Me.Cursor = Cursors.WaitCursor
            Try
                err = BackupService.Run(target)
            Finally
                Me.Cursor = Cursors.Default
            End Try
            If err IsNot Nothing Then
                AppModal.ErrorBox(Me, err, "Backup failed")
                Return
            End If
            AppSettings.SetText(AppSettings.KeyLastBackup, DateTime.Now.ToString("o"))
            ShowLastBackup()
            Toast.Notify(Me, ModalKind.Success, "Backup saved", target, 6000)
        End Sub

        Private Sub ShowLastBackup()
            Dim last As DateTime
            If DateTime.TryParse(AppSettings.GetText(AppSettings.KeyLastBackup, ""), Nothing, Globalization.DateTimeStyles.RoundtripKind, last) Then
                Dim days = (DateTime.Now.Date - last.Date).Days
                lblLastBackup.Text = String.Format("Last backup: {0:MMM d, yyyy h:mm tt}{1}", last,
                                                   If(days >= 7, String.Format("  ({0} days ago - back up soon)", days), ""))
                lblLastBackup.ForeColor = If(days >= 7, Theme.LowStockText, Theme.TextMuted)
            Else
                lblLastBackup.Text = "Last backup: never - back up regularly to protect your records."
                lblLastBackup.ForeColor = Theme.LowStockText
            End If
        End Sub

        ' ================= load =================
        Private Sub LoadValues()
            txtBizName.Text = AppSettings.BusinessName
            txtBizAddress.Text = AppSettings.BusinessAddress
            txtBizContact.Text = AppSettings.BusinessContact
            numCritical.Value = AppSettings.CriticalPercent
            numHigh.Value = AppSettings.HighMultiplier
            UpdateRulesExample()
            txtFullName.Text = _user.FullName
            ShowLastBackup()
        End Sub
    End Class
End Namespace
