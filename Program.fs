open System
open System.Drawing
open System.Drawing.Drawing2D
open System.Windows.Forms
open SeatLayout

[<EntryPoint>]
[<System.STAThreadAttribute>]
let main argv =

    Application.EnableVisualStyles()

    let seats = createSeats ()

    let mutable selectedSeats: Set<int * int> = Set.empty

    // Available showtimes
    let showtimes =
        [|
            "10:00 AM"
            "01:00 PM"
            "04:00 PM"
            "07:00 PM"
            "10:00 PM"
        |]

    let mutable selectedShowDate = DateTime.Today
    let mutable selectedShowtime = showtimes[0]

    // Colors
    let backgroundColor = Color.FromArgb(15, 23, 42)
    let panelColor = Color.FromArgb(30, 41, 59)
    let greenColor = Color.FromArgb(34, 197, 94)
    let darkGreen = Color.FromArgb(22, 163, 74)
    let whiteColor = Color.White
    let mutedColor = Color.FromArgb(148, 163, 184)

    // Seats already reserved for the selected date and showtime
    let mutable reservedSeatCodes =
        FileManager.readAllTickets ()
        |> List.filter (fun ticket ->
            ticket.ShowDate.Date = selectedShowDate.Date &&
            ticket.Showtime = selectedShowtime &&
            ticket.Status = Ticket.Confirmed
        )
        |> List.map (fun ticket -> ticket.SeatCode)
        |> Set.ofList

    let seatControls =
        Array2D.create totalRows totalColumns (new Panel())

    let refreshReservedSeatCodes () =
        reservedSeatCodes <-
            FileManager.readAllTickets ()
            |> List.filter (fun ticket ->
                ticket.ShowDate.Date = selectedShowDate.Date &&
                ticket.Showtime = selectedShowtime &&
                ticket.Status = Ticket.Confirmed
            )
            |> List.map (fun ticket -> ticket.SeatCode)
            |> Set.ofList

    let refreshSeatDisplay () =
        for r in 0 .. totalRows - 1 do
            for c in 0 .. totalColumns - 1 do
                seatControls[r, c].Invalidate()

    // Main window
    let form = new Form()
    form.Text <- "Cinema Reservation System"
    form.Size <- Size(1000, 780)
    form.MinimumSize <- Size(900, 700)
    form.StartPosition <- FormStartPosition.CenterScreen
    form.BackColor <- backgroundColor
    form.ForeColor <- whiteColor
    form.Font <- new Font("Segoe UI", 10.0f)
    form.AutoScaleMode <- AutoScaleMode.Font

    // Main layout
    let mainLayout = new TableLayoutPanel()
    mainLayout.Dock <- DockStyle.Fill
    mainLayout.ColumnCount <- 1
    mainLayout.RowCount <- 4
    mainLayout.BackColor <- backgroundColor

    mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 120.0f)) |> ignore
    mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 85.0f)) |> ignore
    mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100.0f)) |> ignore
    mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 80.0f)) |> ignore

    // ==========================================
    // HEADER
    // ==========================================

    let header = new Panel()
    header.Dock <- DockStyle.Fill
    header.BackColor <- backgroundColor

    let title = new Label()
    title.Text <- "CINEMA RESERVATION"
    title.Font <- new Font("Segoe UI", 25.0f, FontStyle.Bold)
    title.ForeColor <- whiteColor
    title.AutoSize <- true
    title.Location <- Point(35, 20)

    let subtitle = new Label()
    subtitle.Text <- "STEP 3: Choose your seats after selecting date and showtime"
    subtitle.Font <- new Font("Segoe UI", 11.0f)
    subtitle.ForeColor <- mutedColor
    subtitle.AutoSize <- true
    subtitle.Location <- Point(40, 72)

    // Date selector
    let showDateLabel = new Label()
    showDateLabel.Text <- "STEP 1: SELECT SHOW DATE"
    showDateLabel.Location <- Point(535, 12)
    showDateLabel.Size <- Size(190, 25)
    showDateLabel.Font <- new Font("Segoe UI", 9.0f, FontStyle.Bold)
    showDateLabel.ForeColor <- Color.FromArgb(74, 222, 128)

    let showDatePicker = new DateTimePicker()
    showDatePicker.Location <- Point(535, 42)
    showDatePicker.Size <- Size(190, 30)
    showDatePicker.Font <- new Font("Segoe UI", 10.0f, FontStyle.Bold)
    showDatePicker.Format <- DateTimePickerFormat.Custom
    showDatePicker.CustomFormat <- "dd MMM yyyy"
    showDatePicker.MinDate <- DateTime.Today
    showDatePicker.Value <- DateTime.Today

    // Showtime selector
    let showtimeLabel = new Label()
    showtimeLabel.Text <- "STEP 2: SELECT SHOWTIME"
    showtimeLabel.Location <- Point(750, 12)
    showtimeLabel.Size <- Size(190, 25)
    showtimeLabel.Font <- new Font("Segoe UI", 9.0f, FontStyle.Bold)
    showtimeLabel.ForeColor <- Color.FromArgb(74, 222, 128)

    let showtimeCombo = new ComboBox()
    showtimeCombo.Location <- Point(750, 42)
    showtimeCombo.Size <- Size(190, 30)
    showtimeCombo.Font <- new Font("Segoe UI", 11.0f, FontStyle.Bold)
    showtimeCombo.DropDownStyle <- ComboBoxStyle.DropDownList

    showtimes
    |> Array.iter (fun showtime ->
        showtimeCombo.Items.Add(showtime) |> ignore
    )

    showtimeCombo.SelectedIndex <- 0

    let showtimeHint = new Label()
    showtimeHint.Text <- "Choose date and time before selecting seats."
    showtimeHint.Location <- Point(535, 81)
    showtimeHint.Size <- Size(405, 22)
    showtimeHint.Font <- new Font("Segoe UI", 8.5f)
    showtimeHint.ForeColor <- mutedColor

    header.Controls.Add(title)
    header.Controls.Add(subtitle)
    header.Controls.Add(showDateLabel)
    header.Controls.Add(showDatePicker)
    header.Controls.Add(showtimeLabel)
    header.Controls.Add(showtimeCombo)
    header.Controls.Add(showtimeHint)

    // ==========================================
    // SCREEN
    // ==========================================

    let screenPanel = new Panel()
    screenPanel.Dock <- DockStyle.Fill
    screenPanel.BackColor <- backgroundColor
    screenPanel.Padding <- Padding(150, 12, 150, 12)

    let screenLabel = new Label()
    screenLabel.Text <- "S C R E E N"
    screenLabel.Dock <- DockStyle.Fill
    screenLabel.TextAlign <- ContentAlignment.MiddleCenter
    screenLabel.Font <- new Font("Segoe UI", 14.0f, FontStyle.Bold)
    screenLabel.ForeColor <- whiteColor
    screenLabel.BackColor <- Color.FromArgb(51, 65, 85)

    screenPanel.Controls.Add(screenLabel)

    // ==========================================
    // SEATS GRID
    // ==========================================

    let seatPanel = new TableLayoutPanel()
    seatPanel.Dock <- DockStyle.Fill
    seatPanel.ColumnCount <- totalColumns
    seatPanel.RowCount <- totalRows
    seatPanel.BackColor <- backgroundColor
    seatPanel.Padding <- Padding(100, 20, 100, 20)

    for i in 0 .. totalColumns - 1 do
        seatPanel.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 100.0f / float32 totalColumns)
        ) |> ignore

    for i in 0 .. totalRows - 1 do
        seatPanel.RowStyles.Add(
            new RowStyle(SizeType.Percent, 100.0f / float32 totalRows)
        ) |> ignore

    // Create seats
    for row in 0 .. totalRows - 1 do
        for col in 0 .. totalColumns - 1 do

            let seat = seats[row, col]

            let seatControl = new Panel()
            seatControl.Dock <- DockStyle.Fill
            seatControl.Margin <- Padding(7)
            seatControl.BackColor <- backgroundColor
            seatControl.Cursor <- Cursors.Hand

            seatControls[row, col] <- seatControl

            // Draw seat
            seatControl.Paint.Add(fun e ->

                let g = e.Graphics
                g.SmoothingMode <- SmoothingMode.AntiAlias

                let w = seatControl.ClientSize.Width
                let h = seatControl.ClientSize.Height

                let isReserved =
                    reservedSeatCodes.Contains(seat.SeatCode)

                let isSelected =
                    selectedSeats.Contains((row, col))

                let seatColor =
                    if isReserved then
                        Color.FromArgb(239, 68, 68)
                    elif isSelected then
                        Color.FromArgb(250, 204, 21)
                    else
                        greenColor

                let darkSeatColor =
                    if isReserved then
                        Color.FromArgb(185, 28, 28)
                    elif isSelected then
                        Color.FromArgb(202, 138, 4)
                    else
                        darkGreen

                use seatBrush = new SolidBrush(seatColor)
                use darkBrush = new SolidBrush(darkSeatColor)
                use outlinePen = new Pen(Color.White, 2.0f)

                // Left armrest
                g.FillEllipse(darkBrush, 2, h / 2, 14, h / 3)

                // Right armrest
                g.FillEllipse(darkBrush, w - 16, h / 2, 14, h / 3)

                // Seat back
                let backRect = Rectangle(12, 3, w - 24, h / 2 + 5)

                use backPath = new GraphicsPath()

                backPath.AddArc(backRect.X, backRect.Y, 22, 22, 180.0f, 90.0f)
                backPath.AddArc(backRect.Right - 22, backRect.Y, 22, 22, 270.0f, 90.0f)

                backPath.AddLine(
                    float32 backRect.Right,
                    float32 backRect.Bottom,
                    float32 backRect.X,
                    float32 backRect.Bottom
                )

                backPath.CloseFigure()

                g.FillPath(seatBrush, backPath)
                g.DrawPath(outlinePen, backPath)

                // Seat cushion
                let cushionRect = Rectangle(12, h / 2 + 8, w - 24, h / 3)

                use cushionPath = new GraphicsPath()

                cushionPath.AddArc(cushionRect.X, cushionRect.Y, 14, 14, 180.0f, 90.0f)
                cushionPath.AddArc(cushionRect.Right - 14, cushionRect.Y, 14, 14, 270.0f, 90.0f)
                cushionPath.AddArc(cushionRect.Right - 14, cushionRect.Bottom - 14, 14, 14, 0.0f, 90.0f)
                cushionPath.AddArc(cushionRect.X, cushionRect.Bottom - 14, 14, 14, 90.0f, 90.0f)

                cushionPath.CloseFigure()

                g.FillPath(darkBrush, cushionPath)
                g.DrawPath(outlinePen, cushionPath)

                // Seat number
                use seatFont = new Font("Segoe UI", 14.0f, FontStyle.Bold)
                use textBrush = new SolidBrush(Color.White)

                let textSize = g.MeasureString(seat.SeatCode, seatFont)
                let textX = (float32 w - textSize.Width) / 2.0f
                let textY = float32 (h / 2 - 8)

                use shadowBrush = new SolidBrush(Color.FromArgb(80, 0, 0, 0))

                g.DrawString(
                    seat.SeatCode,
                    seatFont,
                    shadowBrush,
                    textX + 1.5f,
                    textY + 1.5f
                )

                g.DrawString(
                    seat.SeatCode,
                    seatFont,
                    textBrush,
                    textX,
                    textY
                )
            )

            // Select or deselect seats
            seatControl.Click.Add(fun _ ->

                if reservedSeatCodes.Contains(seats[row, col].SeatCode) then

                    MessageBox.Show(
                        "Sorry, this seat is already reserved.",
                        "Seat Unavailable",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning
                    ) |> ignore

                else

                    if selectedSeats.Contains((row, col)) then
                        selectedSeats <- selectedSeats.Remove((row, col))
                    else
                        selectedSeats <- selectedSeats.Add((row, col))

                    refreshSeatDisplay ()
            )

            // Hover effect
            seatControl.MouseEnter.Add(fun _ ->
                seatControl.BackColor <- panelColor
            )

            seatControl.MouseLeave.Add(fun _ ->
                seatControl.BackColor <- backgroundColor
            )

            seatPanel.Controls.Add(seatControl, col, row)

    // ==========================================
    // DATE AND SHOWTIME EVENTS
    // ==========================================

    showDatePicker.ValueChanged.Add(fun _ ->
        selectedShowDate <- showDatePicker.Value.Date
        selectedSeats <- Set.empty
        refreshReservedSeatCodes ()
        refreshSeatDisplay ()
    )

    showtimeCombo.SelectedIndexChanged.Add(fun _ ->
        if showtimeCombo.SelectedItem <> null then
            selectedShowtime <- string showtimeCombo.SelectedItem
            selectedSeats <- Set.empty
            refreshReservedSeatCodes ()
            refreshSeatDisplay ()
    )

    // ==========================================
    // FOOTER
    // ==========================================

    let footer = new FlowLayoutPanel()
    footer.Dock <- DockStyle.Fill
    footer.BackColor <- panelColor
    footer.Padding <- Padding(20, 18, 10, 10)
    footer.FlowDirection <- FlowDirection.LeftToRight
    footer.WrapContents <- false

    // Available seats
    let availableLabel = new Label()
    availableLabel.Text <- "●  Available"
    availableLabel.ForeColor <- greenColor
    availableLabel.Font <- new Font("Segoe UI", 11.0f, FontStyle.Bold)
    availableLabel.AutoSize <- true
    availableLabel.Margin <- Padding(10, 8, 20, 5)

    // Reserved seats
    let reservedLabel = new Label()
    reservedLabel.Text <- "●  Reserved"
    reservedLabel.ForeColor <- Color.FromArgb(248, 113, 113)
    reservedLabel.Font <- new Font("Segoe UI", 11.0f, FontStyle.Bold)
    reservedLabel.AutoSize <- true
    reservedLabel.Margin <- Padding(10, 8, 20, 5)

    // Selected seats
    let selectedLabel = new Label()
    selectedLabel.Text <- "●  Selected"
    selectedLabel.ForeColor <- Color.FromArgb(250, 204, 21)
    selectedLabel.Font <- new Font("Segoe UI", 11.0f, FontStyle.Bold)
    selectedLabel.AutoSize <- true
    selectedLabel.Margin <- Padding(10, 8, 20, 5)

    footer.Controls.Add(availableLabel)
    footer.Controls.Add(reservedLabel)
    footer.Controls.Add(selectedLabel)

    // ==========================================
    // ADD CONTROLS TO MAIN WINDOW
    // ==========================================

    mainLayout.Controls.Add(header, 0, 0)
    mainLayout.Controls.Add(screenPanel, 0, 1)
    mainLayout.Controls.Add(seatPanel, 0, 2)
    mainLayout.Controls.Add(footer, 0, 3)

    form.Controls.Add(mainLayout)

    Application.Run(form)

    0

