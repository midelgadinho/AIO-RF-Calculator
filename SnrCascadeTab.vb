Imports System.Globalization

''' <summary>Noise calculations for a cascade of stages (Friis formula).</summary>
Public Module NoiseCascade

    Public Const Boltzmann As Double = 1.3806E-23   ' J/K
    Public Const T0 As Double = 290.0               ' K

    Public Function DbToLinear(db As Double) As Double
        Return Math.Pow(10.0, db / 10.0)
    End Function

    Public Function LinearToDb(value As Double) As Double
        Return 10.0 * Math.Log10(value)
    End Function

    ''' <summary>Te = T0 (F - 1)</summary>
    Public Function ActiveNoiseTemp(noiseFigureDb As Double) As Double
        Return T0 * (DbToLinear(noiseFigureDb) - 1.0)
    End Function

    ''' <summary>F = 1 + (a - 1) Tphys / T0, so Te = (a - 1) Tphys</summary>
    Public Function AttenuatorNoiseTemp(lossDb As Double, physicalTemp As Double) As Double
        Return (DbToLinear(lossDb) - 1.0) * physicalTemp
    End Function

End Module

<System.ComponentModel.DesignerCategory("Code")>
Public Class SnrCascadeTab
    Inherits TabPage

    Private Const ActiveType As String = "Amplifier / Mixer"
    Private Const PassiveType As String = "Attenuator / Cable"

    Private ReadOnly grid As New DataGridView()
    Private ReadOnly signalIn As New TextBox()
    Private ReadOnly bandwidthIn As New TextBox()
    Private ReadOnly antennaTempIn As New TextBox()
    Private ReadOnly mniIn As New TextBox()

    Private ReadOnly gainOut As TextBox = NewOutput()
    Private ReadOnly nfOut As TextBox = NewOutput()
    Private ReadOnly teqOut As TextBox = NewOutput()
    Private ReadOnly noiseInOut As TextBox = NewOutput()
    Private ReadOnly noiseWattOut As TextBox = NewOutput()
    Private ReadOnly signalOutOut As TextBox = NewOutput()
    Private ReadOnly noiseOutOut As TextBox = NewOutput()
    Private ReadOnly snrInOut As TextBox = NewOutput()
    Private ReadOnly snrOutOut As TextBox = NewOutput()
    Private ReadOnly degradationOut As TextBox = NewOutput()

    Public Sub New()
        Text = "SNR (Cascade)"
        Name = "TabPageSnrCascade"
        BackColor = SystemColors.ControlLight
        Padding = New Padding(6)

        BuildGrid()

        Dim layout As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 2, .RowCount = 3}
        layout.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        layout.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        layout.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        layout.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        layout.RowStyles.Add(New RowStyle(SizeType.AutoSize))

        Dim title As New Label With {
            .Text = "Cascade Noise and SNR Calculator",
            .Font = New Font("Segoe UI", 12.0F, FontStyle.Bold),
            .AutoSize = True
        }

        Dim bottom As Control = BuildBottomPanel()

        layout.Controls.Add(title, 0, 0)
        layout.Controls.Add(grid, 0, 1)
        layout.Controls.Add(BuildButtons(), 1, 1)
        layout.Controls.Add(bottom, 0, 2)
        layout.SetColumnSpan(title, 2)
        layout.SetColumnSpan(bottom, 2)
        Controls.Add(layout)

        antennaTempIn.Text = "290"
        mniIn.Text = "0"
        AddStage()
    End Sub

    ' ---------------- Layout ----------------

    Private Sub BuildGrid()
        grid.Dock = DockStyle.Fill
        grid.AllowUserToAddRows = False
        grid.AllowUserToDeleteRows = False
        grid.AllowUserToResizeRows = False
        grid.MultiSelect = False
        grid.RowHeadersVisible = False
        grid.BackgroundColor = SystemColors.Window
        grid.EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize

        AddTextColumn("StageName", "Stage", 100, False)

        Dim typeColumn As New DataGridViewComboBoxColumn With {
            .Name = "StageType", .HeaderText = "Type", .FillWeight = 140,
            .FlatStyle = FlatStyle.Flat, .SortMode = DataGridViewColumnSortMode.NotSortable
        }
        typeColumn.Items.AddRange(ActiveType, PassiveType)
        grid.Columns.Add(typeColumn)

        AddTextColumn("Gain", "Gain/Loss (dB)", 90, False)
        AddTextColumn("NF", "NF (dB)", 70, False)
        AddTextColumn("Temp", "Tphys (K)", 70, False)
        AddTextColumn("Te", "Te (K)", 70, True)
        AddTextColumn("Contribution", "To Teq (K)", 70, True)

        ' A single click opens the cell, so the type list does not need a double click
        AddHandler grid.CellClick,
            Sub(sender As Object, e As DataGridViewCellEventArgs)
                If e.RowIndex >= 0 AndAlso e.ColumnIndex >= 0 AndAlso Not grid(e.ColumnIndex, e.RowIndex).ReadOnly Then
                    grid.BeginEdit(True)
                End If
            End Sub

        ' Apply the type change immediately, without waiting for the cell to lose focus
        AddHandler grid.CurrentCellDirtyStateChanged,
            Sub()
                If TypeOf grid.CurrentCell Is DataGridViewComboBoxCell AndAlso grid.IsCurrentCellDirty Then
                    grid.CommitEdit(DataGridViewDataErrorContexts.Commit)
                End If
            End Sub

        AddHandler grid.CellValueChanged,
            Sub(sender As Object, e As DataGridViewCellEventArgs)
                If e.RowIndex < 0 Then Return
                Dim column As String = grid.Columns(e.ColumnIndex).Name
                If column = "Te" OrElse column = "Contribution" Then Return
                If column = "StageType" Then UpdateRowState(grid.Rows(e.RowIndex))
                ClearResults()
            End Sub
    End Sub

    Private Sub AddTextColumn(name As String, header As String, weight As Integer, isOutput As Boolean)
        Dim column As New DataGridViewTextBoxColumn With {
            .Name = name, .HeaderText = header, .FillWeight = weight,
            .ReadOnly = isOutput, .SortMode = DataGridViewColumnSortMode.NotSortable
        }
        If isOutput Then column.DefaultCellStyle.BackColor = SystemColors.Control
        grid.Columns.Add(column)
    End Sub

    Private Function BuildButtons() As Control
        Dim panel As New FlowLayoutPanel With {
            .AutoSize = True, .FlowDirection = FlowDirection.TopDown, .WrapContents = False,
            .Margin = New Padding(3, 0, 0, 0)
        }

        panel.Controls.Add(NewButton("Add Stage", Sub() AddAndSelectStage()))
        panel.Controls.Add(NewButton("Remove Stage", Sub() RemoveStage()))
        panel.Controls.Add(NewButton("Move Up", Sub() MoveStage(-1)))
        panel.Controls.Add(NewButton("Move Down", Sub() MoveStage(1)))
        panel.Controls.Add(NewButton("Load Example", Sub() LoadExample()))
        panel.Controls.Add(NewButton("Clear All", Sub() ClearAll()))

        Return panel
    End Function

    Private Function BuildBottomPanel() As Control
        Dim panel As New TableLayoutPanel With {.AutoSize = True, .Dock = DockStyle.Fill, .ColumnCount = 8, .RowCount = 4}
        For i As Integer = 1 To 8
            panel.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        Next

        AddField(panel, 0, 0, "Signal Si (dBm)", signalIn)
        AddField(panel, 0, 1, "Bandwidth (MHz)", bandwidthIn)
        AddField(panel, 0, 2, "Antenna Ti (K)", antennaTempIn)
        AddField(panel, 0, 3, "MNI (dB)", mniIn)

        AddField(panel, 2, 0, "Total gain (dB)", gainOut)
        AddField(panel, 2, 1, "Feq (dB)", nfOut)
        AddField(panel, 2, 2, "Teq (K)", teqOut)

        AddField(panel, 4, 0, "N* input (dBm)", noiseInOut)
        AddField(panel, 4, 1, "N* input (W)", noiseWattOut)
        AddField(panel, 4, 2, "Out signal (dBm)", signalOutOut)
        AddField(panel, 4, 3, "Out noise (dBm)", noiseOutOut)

        AddField(panel, 6, 0, "Input S/N (dB)", snrInOut)
        AddField(panel, 6, 1, "Output S/N (dB)", snrOutOut)
        AddField(panel, 6, 2, "S/N loss (dB)", degradationOut)

        Dim calculateButton As Button = NewButton("Calculate", Sub() Calculate())
        panel.Controls.Add(calculateButton, 3, 3)

        Return panel
    End Function

    Private Shared Sub AddField(panel As TableLayoutPanel, column As Integer, row As Integer,
                                caption As String, box As TextBox)
        Dim label As New Label With {
            .Text = caption, .AutoSize = True, .Anchor = AnchorStyles.Left,
            .Margin = New Padding(If(column = 0, 3, 10), 3, 3, 3)
        }
        box.Width = 80
        panel.Controls.Add(label, column, row)
        panel.Controls.Add(box, column + 1, row)
    End Sub

    Private Shared Function NewOutput() As TextBox
        Return New TextBox With {.ReadOnly = True, .TabStop = False}
    End Function

    Private Shared Function NewButton(caption As String, action As Action) As Button
        Dim button As New Button With {
            .Text = caption, .Size = New Size(110, 27), .Margin = New Padding(0, 0, 0, 1),
            .UseVisualStyleBackColor = True
        }
        AddHandler button.Click, Sub() action()
        Return button
    End Function

    ' ---------------- Stage list ----------------

    Private Sub AddStage(Optional name As String = Nothing, Optional type As String = ActiveType,
                         Optional gain As String = "", Optional nf As String = "",
                         Optional temp As String = "")
        If name Is Nothing Then name = "Stage " & (grid.Rows.Count + 1)
        Dim index As Integer = grid.Rows.Add(name, type, gain, nf, temp, "", "")
        UpdateRowState(grid.Rows(index))
        ClearResults()
    End Sub

    Private Sub AddAndSelectStage()
        grid.EndEdit()
        AddStage()
        grid.CurrentCell = grid.Rows(grid.Rows.Count - 1).Cells("StageName")
    End Sub

    Private Sub RemoveStage()
        If grid.CurrentRow Is Nothing Then Return
        grid.EndEdit()
        grid.Rows.Remove(grid.CurrentRow)
        ClearResults()
    End Sub

    Private Sub MoveStage(offset As Integer)
        If grid.CurrentRow Is Nothing Then Return
        grid.EndEdit()

        Dim row As DataGridViewRow = grid.CurrentRow
        Dim target As Integer = row.Index + offset
        If target < 0 OrElse target >= grid.Rows.Count Then Return

        Dim column As Integer = grid.CurrentCell.ColumnIndex
        grid.CurrentCell = Nothing
        grid.Rows.Remove(row)
        grid.Rows.Insert(target, row)
        grid.CurrentCell = grid.Rows(target).Cells(column)
        ClearResults()
    End Sub

    ''' <summary>Disables the cell that does not apply to the selected stage type.</summary>
    Private Sub UpdateRowState(row As DataGridViewRow)
        Dim passive As Boolean = CStr(row.Cells("StageType").Value) = PassiveType

        SetCellEnabled(row.Cells("NF"), Not passive)
        SetCellEnabled(row.Cells("Temp"), passive)

        If passive AndAlso CellText(row, "Temp") = "" Then row.Cells("Temp").Value = "290"
    End Sub

    Private Shared Sub SetCellEnabled(cell As DataGridViewCell, enabled As Boolean)
        cell.ReadOnly = Not enabled
        cell.Style.BackColor = If(enabled, SystemColors.Window, SystemColors.ControlDark)
        If Not enabled Then cell.Value = ""
    End Sub

    Private Sub LoadExample()
        grid.EndEdit()
        grid.CurrentCell = Nothing
        grid.Rows.Clear()
        AddStage("Cable", PassiveType, "2")
        AddStage("LNA", ActiveType, "20", "1")
        AddStage("Mixer", ActiveType, "-7", "8")
        AddStage("IF amplifier", ActiveType, "30", "4")

        grid.CurrentCell = Nothing

        signalIn.Text = "-90"
        bandwidthIn.Text = "1"
        antennaTempIn.Text = "290"
        mniIn.Text = "0"
        Calculate()
    End Sub

    Private Sub ClearAll()
        grid.EndEdit()
        grid.CurrentCell = Nothing
        grid.Rows.Clear()
        signalIn.Text = ""
        bandwidthIn.Text = ""
        antennaTempIn.Text = "290"
        mniIn.Text = "0"
        AddStage()
    End Sub

    Private Sub ClearResults()
        For Each box As TextBox In {gainOut, nfOut, teqOut, noiseInOut, noiseWattOut,
                                    signalOutOut, noiseOutOut, snrInOut, snrOutOut, degradationOut}
            box.Text = ""
        Next
        For Each row As DataGridViewRow In grid.Rows
            row.Cells("Te").Value = ""
            row.Cells("Contribution").Value = ""
        Next
    End Sub

    ' ---------------- Calculation ----------------

    Private Sub Calculate()
        grid.EndEdit()
        ClearResults()

        Try
            If grid.Rows.Count = 0 Then Throw New FormatException("Add at least one stage.")

            Dim totalGainDb As Double = 0
            Dim teq As Double = 0

            For Each row As DataGridViewRow In grid.Rows
                Dim where As String = "Stage " & (row.Index + 1) & " - "
                Dim gainDb As Double = ReadNumber(CellText(row, "Gain"), where & "Gain/Loss")
                Dim te As Double

                If CStr(row.Cells("StageType").Value) = PassiveType Then
                    ' The loss may be typed as 3 or -3
                    Dim lossDb As Double = Math.Abs(gainDb)
                    Dim temp As Double = ReadNumber(CellText(row, "Temp"), where & "Physical temperature")
                    If temp < 0 Then Throw New FormatException(where & "Temperature cannot be negative.")
                    te = NoiseCascade.AttenuatorNoiseTemp(lossDb, temp)
                    gainDb = -lossDb
                Else
                    Dim nfDb As Double = ReadNumber(CellText(row, "NF"), where & "NF")
                    If nfDb < 0 Then Throw New FormatException(where & "NF cannot be negative.")
                    te = NoiseCascade.ActiveNoiseTemp(nfDb)
                End If

                ' Friis: each stage is divided by the gain that precedes it
                Dim contribution As Double = te / NoiseCascade.DbToLinear(totalGainDb)
                teq += contribution
                totalGainDb += gainDb

                row.Cells("Te").Value = te.ToString("0.##")
                row.Cells("Contribution").Value = contribution.ToString("0.##")
            Next

            Dim nfTotalDb As Double = NoiseCascade.LinearToDb(1.0 + teq / NoiseCascade.T0)

            gainOut.Text = totalGainDb.ToString("0.00")
            nfOut.Text = nfTotalDb.ToString("0.00")
            teqOut.Text = teq.ToString("0.00")

            ' Bandwidth is needed for noise power; the signal is only needed for S/N
            If bandwidthIn.Text.Trim() = "" Then
                If signalIn.Text.Trim() <> "" Then Throw New FormatException("Enter the bandwidth.")
                Return
            End If

            Dim bandwidthHz As Double = ReadNumber(bandwidthIn.Text, "Bandwidth") * 1000000.0
            Dim antennaTemp As Double = ReadNumber(antennaTempIn.Text, "Antenna temperature")
            Dim mniDb As Double = If(mniIn.Text.Trim() = "", 0.0, ReadNumber(mniIn.Text, "MNI"))
            If bandwidthHz <= 0 Then Throw New FormatException("Bandwidth must be greater than zero.")
            If antennaTemp < 0 Then Throw New FormatException("Antenna temperature cannot be negative.")
            If antennaTemp + teq <= 0 Then Throw New FormatException("Ti + Teq must be greater than zero.")

            Dim noiseW As Double = NoiseCascade.Boltzmann * (antennaTemp + teq) * bandwidthHz
            Dim noiseDbm As Double = NoiseCascade.LinearToDb(noiseW) + 30.0

            noiseInOut.Text = noiseDbm.ToString("0.00")
            noiseWattOut.Text = noiseW.ToString("0.###E+0")
            noiseOutOut.Text = (noiseDbm + totalGainDb).ToString("0.00")

            If signalIn.Text.Trim() = "" Then Return

            Dim signalDbm As Double = ReadNumber(signalIn.Text, "Input signal")
            Dim snrOutDb As Double = signalDbm - noiseDbm + mniDb
            signalOutOut.Text = (signalDbm + totalGainDb).ToString("0.00")
            snrOutOut.Text = snrOutDb.ToString("0.00")

            ' With a noiseless source (Ti = 0) the input S/N is infinite
            If antennaTemp > 0 Then
                Dim inputNoiseDbm As Double =
                    NoiseCascade.LinearToDb(NoiseCascade.Boltzmann * antennaTemp * bandwidthHz) + 30.0
                snrInOut.Text = (signalDbm - inputNoiseDbm).ToString("0.00")
                degradationOut.Text = (noiseDbm - inputNoiseDbm).ToString("0.00")
            End If

        Catch ex As FormatException
            ClearResults()
            MessageBox.Show(ex.Message, "SNR (Cascade)", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Try
    End Sub

    Private Shared Function CellText(row As DataGridViewRow, column As String) As String
        Return Convert.ToString(row.Cells(column).Value).Trim()
    End Function

    ''' <summary>Accepts both "." and "," as the decimal separator.</summary>
    Private Shared Function ReadNumber(text As String, field As String) As Double
        Dim value As Double
        If Not Double.TryParse(text.Trim().Replace(","c, "."c), NumberStyles.Float,
                               CultureInfo.InvariantCulture, value) OrElse Not Double.IsFinite(value) Then
            Throw New FormatException(field & ": enter a valid number.")
        End If
        Return value
    End Function

End Class
