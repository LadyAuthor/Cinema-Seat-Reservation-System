
open System
open System.Drawing
open System.Drawing.Drawing2D
open System.Windows.Forms
open SeatLayout
open Booking
open QuestPDF.Fluent
open QuestPDF.Helpers

[<EntryPoint>]
[<System.STAThreadAttribute>]
let main argv =

    Application.EnableVisualStyles()

    QuestPDF.Settings.License <- QuestPDF.Infrastructure.LicenseType.Community

    let seats = createSeats ()

    // Expire old bookings when the application starts
    expirePastBookings () |> ignore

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

    // Automatically check expired bookings every minute
    let expiryTimer = new System.Windows.Forms.Timer()
    expiryTimer.Interval <- 60000

    expiryTimer.Tick.Add(fun _ ->
        expirePastBookings () |> ignore
        refreshReservedSeatCodes ()
        refreshSeatDisplay ()
    )

    expiryTimer.Start()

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
    // DOWNLOAD TICKETS AS ONE PDF FILE
    // ==========================================

    let downloadTicketsPdf
        (bookingId: string)
        (customerName: string)
        (showDate: DateTime)
        (showtime: string)
        (tickets: Ticket.Ticket list)
        (owner: Form) =

        use saveDialog = new SaveFileDialog()
        saveDialog.Title <- "Save Cinema Tickets"
        saveDialog.Filter <- "PDF Files (*.pdf)|*.pdf"
        saveDialog.DefaultExt <- "pdf"
        saveDialog.AddExtension <- true
        saveDialog.FileName <- sprintf "Cinema_Tickets_%s.pdf" bookingId

        if saveDialog.ShowDialog(owner) = DialogResult.OK then
            try
                Document.Create(fun document ->
                    for ticket in tickets do
                        document.Page(fun page ->
                            page.Size(PageSizes.A4) |> ignore
                            page.Margin(45f) |> ignore

                            page.Content().Column(fun column ->
                                column.Spacing(15f) |> ignore

                                column.Item().Text("CINEMA RESERVATION")
                                    .FontSize(26f).Bold().FontColor(Colors.Green.Darken2) |> ignore

                                column.Item().Text("YOUR CINEMA TICKET")
                                    .FontSize(18f).Bold() |> ignore

                                column.Item().Text(sprintf "BOOKING ID: %s" bookingId)
                                    .FontSize(19f).Bold().FontColor(Colors.Green.Darken2) |> ignore

                                column.Item().Text(sprintf "TICKET ID: %s" ticket.TicketId)
                                    .FontSize(14f) |> ignore

                                column.Item().Text(sprintf "CUSTOMER NAME: %s" customerName)
                                    .FontSize(14f) |> ignore

                                column.Item().Text(sprintf "SEAT: %s" ticket.SeatCode)
                                    .FontSize(16f).Bold() |> ignore

                                column.Item().Text(sprintf "SHOW DATE: %s" (showDate.ToString("dd MMM yyyy")))
                                    .FontSize(14f) |> ignore

                                column.Item().Text(sprintf "SHOWTIME: %s" showtime)
                                    .FontSize(14f) |> ignore

                                column.Item().Text("STATUS: CONFIRMED")
                                    .FontSize(14f).Bold().FontColor(Colors.Green.Darken2) |> ignore

                                column.Item().PaddingTop(25f)
                                    .Text("Please keep this ticket and present it at the cinema.")
                                    .FontSize(11f).FontColor(Colors.Grey.Darken2) |> ignore
                            ) |> ignore

                            page.Footer().AlignCenter()
                                .Text("Cinema Reservation System") |> ignore
                        ) |> ignore
                ).GeneratePdf(saveDialog.FileName)

                MessageBox.Show(
                    "Your tickets have been downloaded successfully!",
                    "Download Complete",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                ) |> ignore
            with ex ->
                MessageBox.Show(
                    "Could not generate PDF: " + ex.Message,
                    "PDF Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                ) |> ignore

    // ==========================================
    // BOOKING CONFIRMATION WINDOW
    // ==========================================

    let showBookingConfirmation
        (bookingId: string)
        (customerName: string)
        (showDate: DateTime)
        (showtime: string)
        (tickets: Ticket.Ticket list) =

        let confirmationForm = new Form()
        confirmationForm.Text <- "Booking Confirmation"
        confirmationForm.Size <- Size(680, 720)
        confirmationForm.MinimumSize <- Size(600, 620)
        confirmationForm.StartPosition <- FormStartPosition.CenterParent
        confirmationForm.FormBorderStyle <- FormBorderStyle.FixedDialog
        confirmationForm.MaximizeBox <- false
        confirmationForm.MinimizeBox <- false
        confirmationForm.BackColor <- backgroundColor
        confirmationForm.ForeColor <- whiteColor
        confirmationForm.Font <- new Font("Segoe UI", 10.0f)

        let container = new Panel()
        container.Dock <- DockStyle.Fill
        container.AutoScroll <- true
        container.BackColor <- backgroundColor

        let contentPanel = new Panel()
        contentPanel.Location <- Point(0, 0)
        contentPanel.Size <- Size(640, 730)
        contentPanel.BackColor <- backgroundColor

        container.Controls.Add(contentPanel)

        // Success icon
        let successIcon = new Label()
        successIcon.Text <- "✓"
        successIcon.Size <- Size(76, 76)
        successIcon.Location <- Point(270, 20)
        successIcon.TextAlign <- ContentAlignment.MiddleCenter
        successIcon.Font <- new Font("Segoe UI", 38.0f, FontStyle.Bold)
        successIcon.ForeColor <- Color.White
        successIcon.BackColor <- greenColor

        // Success title
        let successTitle = new Label()
        successTitle.Text <- "BOOKING CONFIRMED!"
        successTitle.Location <- Point(40, 110)
        successTitle.Size <- Size(570, 42)
        successTitle.TextAlign <- ContentAlignment.MiddleCenter
        successTitle.Font <- new Font("Segoe UI", 22.0f, FontStyle.Bold)
        successTitle.ForeColor <- greenColor

        let successSubtitle = new Label()
        successSubtitle.Text <- "Your seats have been successfully reserved."
        successSubtitle.Location <- Point(40, 152)
        successSubtitle.Size <- Size(570, 28)
        successSubtitle.TextAlign <- ContentAlignment.MiddleCenter
        successSubtitle.Font <- new Font("Segoe UI", 10.5f)
        successSubtitle.ForeColor <- mutedColor

        // Booking ID panel
        let bookingPanel = new Panel()
        bookingPanel.Location <- Point(35, 195)
        bookingPanel.Size <- Size(580, 85)
        bookingPanel.BackColor <- panelColor

        let bookingCaption = new Label()
        bookingCaption.Text <- "BOOKING REFERENCE"
        bookingCaption.Location <- Point(20, 12)
        bookingCaption.Size <- Size(540, 22)
        bookingCaption.Font <- new Font("Segoe UI", 9.0f, FontStyle.Bold)
        bookingCaption.ForeColor <- mutedColor

        let bookingValue = new Label()
        bookingValue.Text <- bookingId
        bookingValue.Location <- Point(20, 36)
        bookingValue.Size <- Size(540, 35)
        bookingValue.Font <- new Font("Segoe UI", 19.0f, FontStyle.Bold)
        bookingValue.ForeColor <- whiteColor

        bookingPanel.Controls.Add(bookingCaption)
        bookingPanel.Controls.Add(bookingValue)

        // Details heading
        let detailsHeading = new Label()
        detailsHeading.Text <- "BOOKING DETAILS"
        detailsHeading.Location <- Point(40, 300)
        detailsHeading.Size <- Size(560, 28)
        detailsHeading.Font <- new Font("Segoe UI", 12.0f, FontStyle.Bold)
        detailsHeading.ForeColor <- whiteColor

        // Customer card
        let customerPanel = new Panel()
        customerPanel.Location <- Point(35, 335)
        customerPanel.Size <- Size(280, 90)
        customerPanel.BackColor <- panelColor

        let customerCaption = new Label()
        customerCaption.Text <- "CUSTOMER NAME"
        customerCaption.Location <- Point(15, 12)
        customerCaption.Size <- Size(250, 22)
        customerCaption.Font <- new Font("Segoe UI", 8.5f, FontStyle.Bold)
        customerCaption.ForeColor <- mutedColor

        let customerValue = new Label()
        customerValue.Text <- customerName
        customerValue.Location <- Point(15, 39)
        customerValue.Size <- Size(250, 35)
        customerValue.Font <- new Font("Segoe UI", 12.0f, FontStyle.Bold)
        customerValue.ForeColor <- whiteColor

        customerPanel.Controls.Add(customerCaption)
        customerPanel.Controls.Add(customerValue)

        // Date and time card
        let timePanel = new Panel()
        timePanel.Location <- Point(330, 335)
        timePanel.Size <- Size(285, 90)
        timePanel.BackColor <- panelColor

        let timeCaption = new Label()
        timeCaption.Text <- "SHOW DATE & TIME"
        timeCaption.Location <- Point(15, 12)
        timeCaption.Size <- Size(250, 22)
        timeCaption.Font <- new Font("Segoe UI", 8.5f, FontStyle.Bold)
        timeCaption.ForeColor <- mutedColor

        let timeValue = new Label()
        timeValue.Text <- showDate.ToString("dd MMM yyyy") + " | " + showtime
        timeValue.Location <- Point(15, 39)
        timeValue.Size <- Size(250, 35)
        timeValue.Font <- new Font("Segoe UI", 11.0f, FontStyle.Bold)
        timeValue.ForeColor <- greenColor

        timePanel.Controls.Add(timeCaption)
        timePanel.Controls.Add(timeValue)

        // Reserved seats card
        let seatsPanel = new Panel()
        seatsPanel.Location <- Point(35, 440)
        seatsPanel.Size <- Size(580, 85)
        seatsPanel.BackColor <- panelColor

        let seatsCaption = new Label()
        seatsCaption.Text <- "RESERVED SEATS"
        seatsCaption.Location <- Point(18, 10)
        seatsCaption.Size <- Size(540, 22)
        seatsCaption.Font <- new Font("Segoe UI", 9.0f, FontStyle.Bold)
        seatsCaption.ForeColor <- mutedColor

        let seatCodes =
            tickets
            |> List.map (fun ticket -> ticket.SeatCode)
            |> String.concat "     "

        let seatsValue = new Label()
        seatsValue.Text <- seatCodes
        seatsValue.Location <- Point(18, 35)
        seatsValue.Size <- Size(540, 35)
        seatsValue.Font <- new Font("Segoe UI", 17.0f, FontStyle.Bold)
        seatsValue.ForeColor <- greenColor

        seatsPanel.Controls.Add(seatsCaption)
        seatsPanel.Controls.Add(seatsValue)

        // Ticket heading
        let ticketHeading = new Label()
        ticketHeading.Text <- sprintf "TICKET DETAILS (%d tickets)" tickets.Length
        ticketHeading.Location <- Point(40, 540)
        ticketHeading.Size <- Size(560, 28)
        ticketHeading.Font <- new Font("Segoe UI", 12.0f, FontStyle.Bold)
        ticketHeading.ForeColor <- whiteColor

        // Ticket list
        let ticketList = new FlowLayoutPanel()
        ticketList.Location <- Point(35, 575)
        ticketList.Size <- Size(580, 75)
        ticketList.AutoScroll <- true
        ticketList.FlowDirection <- FlowDirection.TopDown
        ticketList.WrapContents <- false
        ticketList.BackColor <- panelColor
        ticketList.Padding <- Padding(10)

        for ticket in tickets do

            let ticketCard = new Panel()
            ticketCard.Size <- Size(530, 48)
            ticketCard.BackColor <- Color.FromArgb(39, 52, 72)
            ticketCard.Margin <- Padding(3)

            let ticketIdLabel = new Label()
            ticketIdLabel.Text <- ticket.TicketId
            ticketIdLabel.Location <- Point(12, 10)
            ticketIdLabel.Size <- Size(310, 28)
            ticketIdLabel.Font <- new Font("Segoe UI", 10.0f, FontStyle.Bold)
            ticketIdLabel.ForeColor <- whiteColor

            let ticketSeatLabel = new Label()
            ticketSeatLabel.Text <- "Seat: " + ticket.SeatCode
            ticketSeatLabel.Location <- Point(350, 10)
            ticketSeatLabel.Size <- Size(150, 28)
            ticketSeatLabel.Font <- new Font("Segoe UI", 10.0f, FontStyle.Bold)
            ticketSeatLabel.ForeColor <- greenColor

            ticketCard.Controls.Add(ticketIdLabel)
            ticketCard.Controls.Add(ticketSeatLabel)

            ticketList.Controls.Add(ticketCard)

        // Download all tickets in one PDF file
        let downloadButton = new Button()
        downloadButton.Text <- "DOWNLOAD TICKETS"
        downloadButton.Size <- Size(220, 45)
        downloadButton.Location <- Point(70, 655)
        downloadButton.BackColor <- Color.FromArgb(37, 99, 235)
        downloadButton.ForeColor <- Color.White
        downloadButton.Font <- new Font("Segoe UI", 10.0f, FontStyle.Bold)
        downloadButton.FlatStyle <- FlatStyle.Flat
        downloadButton.FlatAppearance.BorderSize <- 0
        downloadButton.Cursor <- Cursors.Hand

        downloadButton.Click.Add(fun _ ->
            downloadTicketsPdf bookingId customerName showDate showtime tickets confirmationForm
        )

        // Done button
        let closeButton = new Button()
        closeButton.Text <- "DONE"
        closeButton.Size <- Size(160, 45)
        closeButton.Location <- Point(390, 655)
        closeButton.BackColor <- greenColor
        closeButton.ForeColor <- Color.White
        closeButton.Font <- new Font("Segoe UI", 11.0f, FontStyle.Bold)
        closeButton.FlatStyle <- FlatStyle.Flat
        closeButton.FlatAppearance.BorderSize <- 0
        closeButton.Cursor <- Cursors.Hand

        closeButton.Click.Add(fun _ ->
            confirmationForm.Close()
        )

        confirmationForm.AcceptButton <- closeButton

        contentPanel.Controls.Add(successIcon)
        contentPanel.Controls.Add(successTitle)
        contentPanel.Controls.Add(successSubtitle)
        contentPanel.Controls.Add(bookingPanel)
        contentPanel.Controls.Add(detailsHeading)
        contentPanel.Controls.Add(customerPanel)
        contentPanel.Controls.Add(timePanel)
        contentPanel.Controls.Add(seatsPanel)
        contentPanel.Controls.Add(ticketHeading)
        contentPanel.Controls.Add(ticketList)
        contentPanel.Controls.Add(downloadButton)
        contentPanel.Controls.Add(closeButton)

        confirmationForm.Controls.Add(container)

        confirmationForm.ShowDialog(form) |> ignore

    // ==========================================
    // BOOKING DIALOG
    // ==========================================

    let showBookingDialog () =

        let dialog = new Form()
        dialog.Text <- "Confirm Booking"
        dialog.Size <- Size(430, 300)
        dialog.StartPosition <- FormStartPosition.CenterParent
        dialog.FormBorderStyle <- FormBorderStyle.FixedDialog
        dialog.MaximizeBox <- false
        dialog.MinimizeBox <- false
        dialog.BackColor <- panelColor
        dialog.ForeColor <- whiteColor
        dialog.Font <- new Font("Segoe UI", 10.0f)

        let nameLabel = new Label()
        nameLabel.Text <- "Customer Name"
        nameLabel.Location <- Point(30, 25)
        nameLabel.AutoSize <- true
        nameLabel.ForeColor <- whiteColor

        let nameBox = new TextBox()
        nameBox.Location <- Point(30, 55)
        nameBox.Size <- Size(350, 30)
        nameBox.Font <- new Font("Segoe UI", 11.0f)

        let timeLabel = new Label()
        timeLabel.Text <- "Selected Show Date & Showtime"
        timeLabel.Location <- Point(30, 110)
        timeLabel.AutoSize <- true
        timeLabel.ForeColor <- whiteColor

        let timeValue = new Label()
        timeValue.Text <-
            selectedShowDate.ToString("dd MMM yyyy") + " | " + selectedShowtime

        timeValue.Location <- Point(30, 140)
        timeValue.Size <- Size(350, 30)
        timeValue.Font <- new Font("Segoe UI", 12.0f, FontStyle.Bold)
        timeValue.ForeColor <- Color.FromArgb(74, 222, 128)

        let confirmButton = new Button()
        confirmButton.Text <- "Confirm"
        confirmButton.Location <- Point(190, 200)
        confirmButton.Size <- Size(90, 38)
        confirmButton.BackColor <- greenColor
        confirmButton.ForeColor <- Color.White
        confirmButton.FlatStyle <- FlatStyle.Flat
        confirmButton.FlatAppearance.BorderSize <- 0

        let cancelButton = new Button()
        cancelButton.Text <- "Cancel"
        cancelButton.Location <- Point(290, 200)
        cancelButton.Size <- Size(90, 38)
        cancelButton.BackColor <- Color.FromArgb(71, 85, 105)
        cancelButton.ForeColor <- Color.White
        cancelButton.FlatStyle <- FlatStyle.Flat
        cancelButton.FlatAppearance.BorderSize <- 0

        confirmButton.Click.Add(fun _ ->

            if String.IsNullOrWhiteSpace(nameBox.Text) then

                MessageBox.Show(
                    "Please enter the customer name.",
                    "Missing Information",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                ) |> ignore

            else
                dialog.DialogResult <- DialogResult.OK
                dialog.Close()
        )

        cancelButton.Click.Add(fun _ ->
            dialog.DialogResult <- DialogResult.Cancel
            dialog.Close()
        )

        dialog.AcceptButton <- confirmButton
        dialog.CancelButton <- cancelButton

        dialog.Controls.Add(nameLabel)
        dialog.Controls.Add(nameBox)
        dialog.Controls.Add(timeLabel)
        dialog.Controls.Add(timeValue)
        dialog.Controls.Add(confirmButton)
        dialog.Controls.Add(cancelButton)

        if dialog.ShowDialog(form) = DialogResult.OK then

            let customerName = nameBox.Text.Trim()
            let showDate = selectedShowDate.Date
            let showtime = selectedShowtime

            let chosenSeats =
                selectedSeats
                |> Set.toList
                |> List.sort

            match bookSeats seats chosenSeats showDate showtime customerName with

            | Some (tickets: Ticket.Ticket list) ->

                let bookingId: string = tickets.Head.BookingId

                selectedSeats <- Set.empty

                refreshReservedSeatCodes ()
                refreshSeatDisplay ()

                showBookingConfirmation
                    bookingId
                    customerName
                    showDate
                    showtime
                    tickets

            | None ->

                MessageBox.Show(
                    "Booking failed. Please try again.",
                    "Booking Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                ) |> ignore

    // ==========================================
    // CANCEL BOOKING DIALOG
    // ==========================================

    let showCancelBookingDialog () =

        let dialog = new Form()
        dialog.Text <- "Cancel Booking"
        dialog.Size <- Size(430, 250)
        dialog.StartPosition <- FormStartPosition.CenterParent
        dialog.FormBorderStyle <- FormBorderStyle.FixedDialog
        dialog.MaximizeBox <- false
        dialog.MinimizeBox <- false
        dialog.BackColor <- panelColor
        dialog.ForeColor <- whiteColor
        dialog.Font <- new Font("Segoe UI", 10.0f)

        let heading = new Label()
        heading.Text <- "Enter your Booking ID"
        heading.Location <- Point(30, 25)
        heading.Size <- Size(350, 30)
        heading.ForeColor <- whiteColor
        heading.Font <- new Font("Segoe UI", 11.0f, FontStyle.Bold)

        let bookingIdBox = new TextBox()
        bookingIdBox.Location <- Point(30, 65)
        bookingIdBox.Size <- Size(350, 32)
        bookingIdBox.Font <- new Font("Segoe UI", 11.0f)

        let warningLabel = new Label()
        warningLabel.Text <- "Cancellation is allowed before the show starts only."
        warningLabel.Location <- Point(30, 105)
        warningLabel.Size <- Size(350, 35)
        warningLabel.ForeColor <- Color.FromArgb(248, 191, 100)
        warningLabel.Font <- new Font("Segoe UI", 8.5f)

        let cancelButton = new Button()
        cancelButton.Text <- "Cancel Booking"
        cancelButton.Location <- Point(190, 155)
        cancelButton.Size <- Size(190, 40)
        cancelButton.BackColor <- Color.FromArgb(220, 38, 38)
        cancelButton.ForeColor <- Color.White
        cancelButton.FlatStyle <- FlatStyle.Flat
        cancelButton.FlatAppearance.BorderSize <- 0

        let closeButton = new Button()
        closeButton.Text <- "Close"
        closeButton.Location <- Point(80, 155)
        closeButton.Size <- Size(95, 40)
        closeButton.BackColor <- Color.FromArgb(71, 85, 105)
        closeButton.ForeColor <- Color.White
        closeButton.FlatStyle <- FlatStyle.Flat
        closeButton.FlatAppearance.BorderSize <- 0

        cancelButton.Click.Add(fun _ ->

            if String.IsNullOrWhiteSpace(bookingIdBox.Text) then

                MessageBox.Show(
                    "Please enter your Booking ID.",
                    "Missing Information",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                ) |> ignore

            else

                let answer =
                    MessageBox.Show(
                        "Are you sure you want to cancel this booking?",
                        "Confirm Cancellation",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question
                    )

                if answer = DialogResult.Yes then

                    match cancelBooking bookingIdBox.Text with

                    | Ok count ->

                        MessageBox.Show(
                            sprintf "Booking cancelled successfully.\n%d ticket(s) cancelled." count,
                            "Cancellation Successful",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information
                        ) |> ignore

                        refreshReservedSeatCodes ()
                        selectedSeats <- Set.empty
                        refreshSeatDisplay ()

                        dialog.Close()

                    | Error message ->

                        MessageBox.Show(
                            message,
                            "Cancellation Failed",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning
                        ) |> ignore
        )

        closeButton.Click.Add(fun _ ->
            dialog.Close()
        )

        dialog.Controls.Add(heading)
        dialog.Controls.Add(bookingIdBox)
        dialog.Controls.Add(warningLabel)
        dialog.Controls.Add(cancelButton)
        dialog.Controls.Add(closeButton)

        dialog.ShowDialog(form) |> ignore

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

    // Confirm booking button
    let bookingButton = new Button()
    bookingButton.Text <- "Confirm Booking"
    bookingButton.Size <- Size(170, 42)
    bookingButton.BackColor <- greenColor
    bookingButton.ForeColor <- Color.White
    bookingButton.Font <- new Font("Segoe UI", 10.0f, FontStyle.Bold)
    bookingButton.FlatStyle <- FlatStyle.Flat
    bookingButton.FlatAppearance.BorderSize <- 0
    bookingButton.Cursor <- Cursors.Hand
    bookingButton.Margin <- Padding(15, 0, 5, 0)

    bookingButton.Click.Add(fun _ ->

        if Set.isEmpty selectedSeats then

            MessageBox.Show(
                "Please select at least one seat first.",
                "No Seats Selected",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning
            ) |> ignore

        else
            showBookingDialog ()
    )

    // Cancel booking button
    let cancelBookingButton = new Button()
    cancelBookingButton.Text <- "Cancel Booking"
    cancelBookingButton.Size <- Size(150, 42)
    cancelBookingButton.BackColor <- Color.FromArgb(220, 38, 38)
    cancelBookingButton.ForeColor <- Color.White
    cancelBookingButton.Font <- new Font("Segoe UI", 10.0f, FontStyle.Bold)
    cancelBookingButton.FlatStyle <- FlatStyle.Flat
    cancelBookingButton.FlatAppearance.BorderSize <- 0
    cancelBookingButton.Cursor <- Cursors.Hand
    cancelBookingButton.Margin <- Padding(8, 0, 5, 0)

    cancelBookingButton.Click.Add(fun _ ->
        showCancelBookingDialog ()
    )

    footer.Controls.Add(availableLabel)
    footer.Controls.Add(reservedLabel)
    footer.Controls.Add(selectedLabel)
    footer.Controls.Add(bookingButton)
    footer.Controls.Add(cancelBookingButton)

    // ==========================================
    // ADD CONTROLS TO MAIN WINDOW
    // ==========================================

    mainLayout.Controls.Add(header, 0, 0)
    mainLayout.Controls.Add(screenPanel, 0, 1)
    mainLayout.Controls.Add(seatPanel, 0, 2)
    mainLayout.Controls.Add(footer, 0, 3)

    form.Controls.Add(mainLayout)

    // Stop timer when the application closes
    form.FormClosed.Add(fun _ ->
        expiryTimer.Stop()
        expiryTimer.Dispose()
    )

    Application.Run(form)

    0
