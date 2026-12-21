Imports System.Reflection.Emit
Imports System.Windows

Public Class Form1

    ' ---------------- Automatic scaling ----------------
    ' The whole layout (positions, sizes, fonts, grid rows) is scaled by one factor so that it
    ' always fills the window as much as its proportions allow, centred, without scroll bars.

    Private NotInheritable Class BaseInfo
        Public Bounds As Rectangle
        Public Font As Font
        Public KeepBounds As Boolean   ' position/size handled by Dock or by the tab control
        Public SizeOnly As Boolean     ' inside a table/flow layout: only the size is scaled
        Public RowHeight As Integer    ' DataGridView only
    End Class

    Private Const MinScale As Single = 0.6F
    Private Const MaxScale As Single = 4.0F
    Private Const ScaleStep As Single = 0.05F

    Private ReadOnly baseline As New Dictionary(Of Control, BaseInfo)
    Private ReadOnly fontCache As New Dictionary(Of String, Font)
    Private baseW As Integer, baseH As Integer
    Private tabHeight0 As Integer, tabHeader0 As Integer, link0 As Integer
    Private lastScale As Single = -1.0F

    Private Sub Form1_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        TabControl1.TabPages.Add(New SnrCascadeTab())
        FitTabRows()
        ClientSize = PanelRoot.Size

        baseW = PanelRoot.Width
        baseH = PanelRoot.Height
        tabHeight0 = TabControl1.Height
        tabHeader0 = TabHeaderHeight()
        link0 = LinkLabel1.Top
        Record(PanelRoot)

        MinimumSize = New Size(Width - ClientSize.Width + CInt(baseW * MinScale),
                               Height - ClientSize.Height + CInt(baseH * MinScale))
        UpdateLayoutScale()
    End Sub

    ' The tabs wrap onto extra rows when they do not fit in one. Grow the layout by those
    ' rows so the content of every page keeps its original height.
    Private Sub FitTabRows()
        Dim extra = (TabControl1.RowCount - 1) * TabControl1.GetTabRect(0).Height
        If extra <= 0 Then Return
        TabControl1.Height += extra
        LinkLabel1.Top += extra
        PanelRoot.Height += extra
    End Sub

    Private Function TabHeaderHeight() As Integer
        If TabControl1.TabCount = 0 Then Return 0
        Return TabControl1.RowCount * TabControl1.GetTabRect(0).Height
    End Function

    ' Remembers the original geometry and font of every control inside the root panel
    Private Sub Record(parent As Control)
        For Each c As Control In parent.Controls
            Dim info As New BaseInfo With {.Bounds = c.Bounds, .Font = c.Font}
            info.KeepBounds = TypeOf c Is TabPage OrElse c.Dock <> DockStyle.None
            info.SizeOnly = TypeOf parent Is TableLayoutPanel OrElse TypeOf parent Is FlowLayoutPanel
            Dim g = TryCast(c, DataGridView)
            If g IsNot Nothing Then info.RowHeight = g.RowTemplate.Height
            baseline(c) = info
            If g Is Nothing Then Record(c)
        Next
    End Sub

    Private Shared Function Px(value As Integer, f As Single) As Integer
        Return CInt(Math.Round(value * f))
    End Function

    Private Function ScaledFont(source As Font, f As Single) As Font
        Dim key = source.Name & "|" & source.SizeInPoints & "|" & CInt(source.Style) & "|" & f
        Dim result As Font = Nothing
        If Not fontCache.TryGetValue(key, result) Then
            result = New Font(source.FontFamily, Math.Max(source.SizeInPoints * f, 4.0F), source.Style, GraphicsUnit.Point)
            fontCache(key) = result
        End If
        Return result
    End Function

    Private Sub UpdateLayoutScale()
        If baseline.Count = 0 Then Return
        Dim cw = ClientSize.Width
        Dim ch = ClientSize.Height
        If cw <= 0 OrElse ch <= 0 Then Return

        Dim raw = Math.Min(cw / CSng(baseW), ch / CSng(baseH))
        raw = Math.Max(MinScale, Math.Min(MaxScale, raw))
        Dim f = CSng(Math.Floor(raw / ScaleStep + 0.0001) * ScaleStep)
        If f < MinScale Then f = MinScale

        If Math.Abs(f - lastScale) > 0.0001F Then
            ApplyScale(f)
            lastScale = f
        End If

        PanelRoot.Left = (cw - PanelRoot.Width) \ 2
        PanelRoot.Top = (ch - PanelRoot.Height) \ 2
    End Sub

    Private Sub ApplyScale(f As Single)
        PanelRoot.SuspendLayout()
        For Each pair In baseline
            Dim c = pair.Key
            Dim b = pair.Value
            If Not TypeOf c Is TabPage Then c.Font = ScaledFont(b.Font, f)

            Dim g = TryCast(c, DataGridView)
            If g IsNot Nothing Then
                g.DefaultCellStyle.Font = ScaledFont(b.Font, f)
                g.ColumnHeadersDefaultCellStyle.Font = ScaledFont(b.Font, f)
                g.RowTemplate.Height = Math.Max(Px(b.RowHeight, f), 8)
                For Each r As DataGridViewRow In g.Rows
                    r.Height = g.RowTemplate.Height
                Next
            End If

            If b.KeepBounds Then Continue For
            If b.SizeOnly Then
                If Not c.AutoSize Then c.Size = New Size(Px(b.Bounds.Width, f), Px(b.Bounds.Height, f))
            Else
                c.Bounds = New Rectangle(Px(b.Bounds.X, f), Px(b.Bounds.Y, f), Px(b.Bounds.Width, f), Px(b.Bounds.Height, f))
            End If
        Next

        ' Tab headers do not scale exactly with the page area, so compensate for the difference
        Dim delta = TabHeaderHeight() - Px(tabHeader0, f)
        TabControl1.Height = Px(tabHeight0, f) + delta
        LinkLabel1.Top = Px(link0, f) + delta
        PanelRoot.Size = New Size(Px(baseW, f), Px(baseH, f) + delta)
        PanelRoot.ResumeLayout(True)
    End Sub

    Private Sub Form1_Resize(sender As Object, e As EventArgs) Handles MyBase.Resize
        UpdateLayoutScale()
    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        Dim frequency = FrequencyIn.Text
        Dim wavelenght = WavelenghtIn.Text

        FrequencyIn.Text = (300 / (wavelenght))
    End Sub

    Private Sub Button2_Click(sender As Object, e As EventArgs) Handles Button2.Click
        Dim frequency = FrequencyIn.Text
        Dim wavelenght = WavelenghtIn.Text

        WavelenghtIn.Text = (300000000 / (frequency * 1000000))
    End Sub

    Private Sub Button3_Click(sender As Object, e As EventArgs) Handles Button3.Click
        FrequencyIn.Text = ""
    End Sub

    Private Sub Button4_Click(sender As Object, e As EventArgs) Handles Button4.Click
        WavelenghtIn.Text = ""
    End Sub

    Private Sub Button5_Click(sender As Object, e As EventArgs) Handles Button5.Click
        FrequencyIn.Text = ""
        WavelenghtIn.Text = ""
    End Sub

    Private Sub Button6_Click(sender As Object, e As EventArgs) Handles Button6.Click
        Dim dbd = dbdIn.Text
        Dim dbi = dbiIn.Text

        dbiIn.Text = (dbd + 2.15)
    End Sub

    Private Sub Button7_Click(sender As Object, e As EventArgs) Handles Button7.Click
        Dim dbd = dbdIn.Text
        Dim dbi = dbiIn.Text

        dbdIn.Text = (dbi - 2.15)
    End Sub

    Private Sub Button9_Click(sender As Object, e As EventArgs) Handles Button9.Click
        dbdIn.Text = ""
    End Sub

    Private Sub Button10_Click(sender As Object, e As EventArgs) Handles Button10.Click
        dbiIn.Text = ""
    End Sub

    Private Sub Button8_Click(sender As Object, e As EventArgs) Handles Button8.Click
        dbdIn.Text = ""
        dbiIn.Text = ""
    End Sub

    Private Sub Button11_Click(sender As Object, e As EventArgs) Handles Button11.Click
        Dim heightm As Double

        heightm = Convert.ToDouble(metersh.Text)

        loskm.Text = Convert.ToString(Math.Sqrt(12.746 * heightm))


    End Sub

    Private Sub Button12_Click(sender As Object, e As EventArgs) Handles Button12.Click
        metersh.Text = ""
        feeth.Text = ""
        loskm.Text = ""
        losmi.Text = ""
    End Sub

    Private Sub Button13_Click(sender As Object, e As EventArgs) Handles Button13.Click
        Dim heightft As Double

        heightft = Convert.ToDouble(feeth.Text)

        losmi.Text = Convert.ToString(Math.Sqrt(heightft) * 1.23)
    End Sub

    Private Sub Button14_Click(sender As Object, e As EventArgs) Handles Button14.Click
        Dim mc As Double

        mc = Convert.ToDouble(mcv.Text)

        ftcv.Text = Convert.ToString(mc * 0.3048)
    End Sub

    Private Sub Button15_Click(sender As Object, e As EventArgs) Handles Button15.Click
        Dim ftc As Double

        ftc = Convert.ToDouble(ftcv.Text)

        mcv.Text = Convert.ToString(ftc / 0.3048)

    End Sub

    Private Sub Button16_Click(sender As Object, e As EventArgs) Handles Button16.Click
        Dim kmc As Double

        kmc = Convert.ToDouble(kmcv.Text)

        micv.Text = Convert.ToString(kmc * 1.609)
    End Sub

    Private Sub Button17_Click(sender As Object, e As EventArgs) Handles Button17.Click
        Dim mic As Double

        mic = Convert.ToDouble(micv.Text)

        kmcv.Text = Convert.ToString(mic / 1.609)
    End Sub

    Private Sub Button18_Click(sender As Object, e As EventArgs) Handles Button18.Click
        Dim inputp As Double
        Dim antgn As Double
        Dim cablel As Double

        inputp = Convert.ToDouble(inputpwr.Text)
        antgn = Convert.ToDouble(antgain.Text)
        cablel = Convert.ToDouble(cableloss.Text)

        Dim eirpdw As Double = (10 * Math.Log10(inputp) + antgn - cablel + 30)
        Dim erpdw As Double = (10 * Math.Log10(inputp) + antgn - cablel - 2.15 + 30)
        Dim eirp As Double = (Math.Pow(10, ((eirpdw - 30) / 10)))
        Dim erp As Double = (Math.Pow(10, ((erpdw - 30) / 10)))


        erpw.Text = Convert.ToString(erp)
        erpdbm.Text = Convert.ToString(erpdw)
        eirpw.Text = Convert.ToString(eirp)
        eirpdbm.Text = Convert.ToString(eirpdw)
    End Sub

    Private Sub Button19_Click(sender As Object, e As EventArgs) Handles Button19.Click
        Dim wattscv As Double

        wattscv = Convert.ToDouble(wattss.Text)

        Dim dbwcvt As Double = (10 * Math.Log10(wattscv) + 30)

        dbms.Text = Convert.ToString(dbwcvt)

    End Sub

    Private Sub Button20_Click(sender As Object, e As EventArgs) Handles Button20.Click
        Dim dbmcv As Double

        dbmcv = Convert.ToDouble(dbms.Text)

        Dim wattscvt As Double = (Math.Pow(10, ((dbmcv - 30) / 10)))

        wattss.Text = Convert.ToString(wattscvt)
    End Sub

    Private Sub Button21_Click(sender As Object, e As EventArgs) Handles Button21.Click
        wattss.Text = ""
        dbms.Text = ""
    End Sub

    Private Sub Button22_Click(sender As Object, e As EventArgs) Handles Button22.Click
        inputpwr.Text = ""
        antgain.Text = ""
        erpw.Text = ""
        erpdbm.Text = ""
        eirpw.Text = ""
        eirpdbm.Text = ""
    End Sub

    Private Sub Button25_Click(sender As Object, e As EventArgs) Handles Button25.Click
        pwrdbm.Text = ""
        fields.Text = ""
    End Sub

    Private Sub Button23_Click(sender As Object, e As EventArgs) Handles Button23.Click
        Dim pdbm As Double
        Dim syz As Double

        pdbm = Convert.ToDouble(pwrdbm.Text)
        syz = Convert.ToDouble(sysz.Text)


        Dim fis As Double = (pdbm + 10 * Math.Log10(syz) + 90)

        fields.Text = Convert.ToString(fis)
    End Sub

    Private Sub Button24_Click(sender As Object, e As EventArgs) Handles Button24.Click
        Dim syz As Double
        Dim fis As Double

        fis = Convert.ToDouble(fields.Text)
        syz = Convert.ToDouble(sysz.Text)

        Dim pdbm As Double = (fis - 10 * Math.Log10(syz) - 90)

        pwrdbm.Text = Convert.ToString(pdbm)
    End Sub

    Private Sub Button26_Click(sender As Object, e As EventArgs) Handles Button26.Click
        TextBox1.Text = ""
        TextBox2.Text = ""
        TextBox3.Text = ""
        TextBox4.Text = ""
    End Sub

    Private Sub Button29_Click(sender As Object, e As EventArgs) Handles Button29.Click
        Dim alphah As Double

        alphah = Convert.ToDouble(TextBox4.Text)

        Dim alpha As Double = (alphah / 100)

        TextBox3.Text = Convert.ToString(alpha)
    End Sub

    Private Sub Button27_Click(sender As Object, e As EventArgs) Handles Button27.Click
        Dim alpha As Double
        Dim met As Double

        alpha = Convert.ToDouble(TextBox3.Text)
        met = Convert.ToDouble(TextBox2.Text)

        Dim total As Double = (alpha * met)

        TextBox1.Text = Convert.ToString(total)

    End Sub

    Private Sub Button28_Click(sender As Object, e As EventArgs) Handles Button28.Click
        Dim total As Double
        Dim met As Double

        total = Convert.ToDouble(TextBox1.Text)
        met = Convert.ToDouble(TextBox2.Text)

        Dim alpha As Double = (total / met)

        TextBox3.Text = Convert.ToString(alpha)
    End Sub

    Private Sub Button30_Click(sender As Object, e As EventArgs) Handles Button30.Click
        Dim dis As Double
        Dim freq As Double

        dis = Convert.ToDouble(TextBox7.Text)
        freq = Convert.ToDouble(TextBox6.Text)

        Dim fsl As Double = (92.442 + 20 * Math.Log10(dis) + 20 * Math.Log10(freq / 1000))

        TextBox5.Text = Convert.ToString(fsl)
    End Sub

    Private Sub Button31_Click(sender As Object, e As EventArgs) Handles Button31.Click
        TextBox5.Text = ""
        TextBox6.Text = ""
        TextBox7.Text = ""
    End Sub

    Private Sub Button32_Click(sender As Object, e As EventArgs) Handles Button32.Click
        TextBox8.Text = ""
        TextBox9.Text = ""
        TextBox10.Text = ""
    End Sub

    Private Sub Button33_Click(sender As Object, e As EventArgs) Handles Button33.Click
        Dim erp As Double
        Dim gt As Double
        Dim fsl As Double
        Dim fadel As Double

        erp = Convert.ToDouble(TextBox10.Text)
        gt = Convert.ToDouble(TextBox9.Text)
        fsl = Convert.ToDouble(TextBox5.Text)
        fadel = Convert.ToDouble(TextBox15.Text)

        Dim prx As Double = (erp + gt - (fsl + fadel))

        TextBox8.Text = Convert.ToString(prx)

    End Sub

    Private Sub Button34_Click(sender As Object, e As EventArgs) Handles Button34.Click
        Dim recpwr As Double
        Dim bandw As Double
        Dim temp As Double

        recpwr = Convert.ToDouble(TextBox11.Text)
        bandw = Convert.ToDouble(TextBox12.Text)
        temp = Convert.ToDouble(TextBox13.Text)

        Dim pwrn As Double = (10 * Math.Log10((1.3806 * 10 ^ -23) * (bandw * 10 ^ 6) * temp))
        Dim snr As Double = ((recpwr - 30) - pwrn)

        TextBox14.Text = Convert.ToString(snr)

    End Sub

    Private Sub Button35_Click(sender As Object, e As EventArgs) Handles Button35.Click
        TextBox11.Text = ""
        TextBox12.Text = ""
        TextBox14.Text = ""
    End Sub
End Class