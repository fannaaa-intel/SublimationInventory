Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Drawing.Imaging
Imports System.Reflection
Imports System.Runtime.InteropServices
Imports System.Windows.Forms

Namespace UI
    ''' <summary>Loads small image assets compiled into the assembly (Assets\*.png).</summary>
    Public Module AppAssets

        Private ReadOnly _cache As New Dictionary(Of String, Image)(StringComparer.OrdinalIgnoreCase)

        ''' <summary>The embedded image whose resource name ends with fileName, or Nothing.</summary>
        Public Function Load(fileName As String) As Image
            Dim img As Image = Nothing
            If _cache.TryGetValue(fileName, img) Then Return img
            Try
                Dim asm = Assembly.GetExecutingAssembly()
                For Each name In asm.GetManifestResourceNames()
                    If name.EndsWith("." & fileName, StringComparison.OrdinalIgnoreCase) Then
                        Using st = asm.GetManifestResourceStream(name)
                            ' Copy so the bitmap does not depend on the (disposed) stream.
                            Using tmp = Image.FromStream(st)
                                img = New Bitmap(tmp)
                            End Using
                        End Using
                        Exit For
                    End If
                Next
            Catch
                img = Nothing
            End Try
            _cache(fileName) = img
            Return img
        End Function

        ''' <summary>
        ''' A black-on-transparent icon recoloured and scaled down to size x size,
        ''' so one asset works on any background colour.
        ''' </summary>
        Public Function TintedIcon(fileName As String, tint As Color, size As Integer) As Image
            Dim src = Load(fileName)
            If src Is Nothing Then Return Nothing
            Dim bmp As New Bitmap(size, size, PixelFormat.Format32bppArgb)
            Using g = Graphics.FromImage(bmp)
                g.InterpolationMode = InterpolationMode.HighQualityBicubic
                g.PixelOffsetMode = PixelOffsetMode.HighQuality
                g.SmoothingMode = SmoothingMode.AntiAlias
                ' Keep alpha, replace RGB with the tint.
                Dim cm As New ColorMatrix(New Single()() {
                    New Single() {0, 0, 0, 0, 0},
                    New Single() {0, 0, 0, 0, 0},
                    New Single() {0, 0, 0, 0, 0},
                    New Single() {0, 0, 0, 1, 0},
                    New Single() {tint.R / 255.0F, tint.G / 255.0F, tint.B / 255.0F, 0, 1}})
                Using ia As New ImageAttributes()
                    ia.SetColorMatrix(cm)
                    g.DrawImage(src, New Rectangle(0, 0, size, size), 0, 0, src.Width, src.Height, GraphicsUnit.Pixel, ia)
                End Using
            End Using
            Return bmp
        End Function
    End Module

    ''' <summary>
    ''' Adds a show/hide eye button inside a password TextBox (Assets\eyeopen.png and
    ''' eyeclose.png). The text box reserves a right margin so typed characters never
    ''' run underneath the icon.
    ''' </summary>
    Public Module PasswordToggle

        Private Const EM_SETMARGINS As Integer = &HD3
        Private Const EC_RIGHTMARGIN As Integer = &H2
        Private Const IconSize As Integer = 20

        <DllImport("user32.dll")>
        Private Function SendMessage(hWnd As IntPtr, msg As Integer, wParam As IntPtr, lParam As IntPtr) As IntPtr
        End Function

        Public Function Attach(txt As TextBox) As PictureBox
            ' Eye = "show password" (text is hidden); crossed eye = "hide password" (text is visible).
            Dim showIcon = AppAssets.TintedIcon("eyeopen.png", Theme.TextMuted, IconSize)
            Dim hideIcon = AppAssets.TintedIcon("eyeclose.png", Theme.TextMuted, IconSize)
            Dim showHover = AppAssets.TintedIcon("eyeopen.png", Theme.TextDark, IconSize)
            Dim hideHover = AppAssets.TintedIcon("eyeclose.png", Theme.TextDark, IconSize)

            txt.UseSystemPasswordChar = True
            Dim pic As New PictureBox With {.Size = New Size(IconSize + 4, IconSize + 4), .SizeMode = PictureBoxSizeMode.CenterImage,
                                            .Cursor = Cursors.Hand, .BackColor = txt.BackColor, .Image = showIcon,
                                            .AccessibleName = "Show password", .Name = "PasswordToggle"}
            Dim tip As New ToolTip()
            tip.SetToolTip(pic, "Show password")
            txt.Controls.Add(pic)

            Dim place As Action = Sub()
                                      pic.Location = New Point(txt.ClientSize.Width - pic.Width - 3,
                                                               Math.Max(0, (txt.ClientSize.Height - pic.Height) \ 2))
                                      If txt.IsHandleCreated Then
                                          SendMessage(txt.Handle, EM_SETMARGINS, New IntPtr(EC_RIGHTMARGIN), New IntPtr((pic.Width + 6) << 16))
                                      End If
                                  End Sub
            place()
            ' The margin lives on the native handle, which is recreated when the password mode flips.
            AddHandler txt.HandleCreated, Sub() place()
            AddHandler txt.Resize, Sub() place()
            AddHandler txt.BackColorChanged, Sub() pic.BackColor = txt.BackColor

            Dim hidden = Function() txt.UseSystemPasswordChar
            AddHandler pic.MouseEnter, Sub() pic.Image = If(hidden(), showHover, hideHover)
            AddHandler pic.MouseLeave, Sub() pic.Image = If(hidden(), showIcon, hideIcon)
            AddHandler pic.Click, Sub()
                                      txt.UseSystemPasswordChar = Not txt.UseSystemPasswordChar
                                      Dim nowHidden = txt.UseSystemPasswordChar
                                      pic.Image = If(nowHidden, showHover, hideHover)
                                      Dim label = If(nowHidden, "Show password", "Hide password")
                                      pic.AccessibleName = label
                                      tip.SetToolTip(pic, label)
                                      place()
                                      txt.Focus()
                                      txt.SelectionStart = txt.TextLength
                                  End Sub
            AddHandler txt.Disposed, Sub() tip.Dispose()
            Return pic
        End Function
    End Module
End Namespace
