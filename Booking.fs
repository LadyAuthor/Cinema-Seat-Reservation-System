
module Booking

open System
open System.Globalization
open SeatLayout
open Ticket
open FileManager

let private getShowDateTime (showDate: DateTime) (showtime: string) =
    let parsedTime =
        DateTime.ParseExact(
            showtime,
            "hh:mm tt",
            CultureInfo.InvariantCulture
        )

    showDate.Date.Add(parsedTime.TimeOfDay)

let expirePastBookings () =
    let currentTickets = readAllTickets ()
    let now = DateTime.Now

    currentTickets
    |> List.map (fun ticket ->
        if ticket.Status = Confirmed then
            let showDateTime =
                getShowDateTime ticket.ShowDate ticket.Showtime

            if showDateTime <= now then
                { ticket with Status = Expired }
            else
                ticket
        else
            ticket
    )

let cancelBooking (bookingId: string) : Result<int, string> =
    let tickets = expirePastBookings ()

    let bookingTickets =
        tickets
        |> List.filter (fun ticket ->
            String.Equals(
                ticket.BookingId,
                bookingId.Trim(),
                StringComparison.OrdinalIgnoreCase
            )
        )

    if List.isEmpty bookingTickets then
        Error "Booking ID was not found."
    else
        let confirmedTickets =
            bookingTickets
            |> List.filter (fun ticket -> ticket.Status = Confirmed)

        if List.isEmpty confirmedTickets then
            if bookingTickets |> List.exists (fun ticket -> ticket.Status = Expired) then
                Error "This booking has expired. It can no longer be cancelled."
            else
                Error "This booking has already been cancelled."
        else
            let showDateTime =
                getShowDateTime
                    confirmedTickets.Head.ShowDate
                    confirmedTickets.Head.Showtime

            if showDateTime <= DateTime.Now then
                Error "The show has already started. Cancellation is not allowed."
            else
                saveCancellationEvent confirmedTickets.Head.BookingId
                Ok confirmedTickets.Length

let bookSeats
    (seats: Seat[,])
    (selectedSeats: (int * int) list)
    (showDate: DateTime)
    (showtime: string)
    (customerName: string)
    : Ticket list option =

    expirePastBookings () |> ignore

    let showDateTime = getShowDateTime showDate showtime

    if List.isEmpty selectedSeats then
        None
    elif showDateTime <= DateTime.Now then
        None
    else
        let existingTickets = readAllTickets ()
        let uniqueSeats = List.distinct selectedSeats

        let invalidSeat =
            uniqueSeats
            |> List.exists (fun (row, col) ->
                not (isValidSeat row col)
            )

        if invalidSeat then
            None
        else
            let unavailableSeat =
                uniqueSeats
                |> List.exists (fun (row, col) ->
                    let seatCode = seats[row, col].SeatCode

                    existingTickets
                    |> List.exists (fun ticket ->
                        ticket.SeatCode = seatCode &&
                        ticket.ShowDate.Date = showDate.Date &&
                        String.Equals(
                            ticket.Showtime,
                            showtime,
                            StringComparison.OrdinalIgnoreCase
                        ) &&
                        ticket.Status = Confirmed
                    )
                )

            if unavailableSeat then
                None
            else
                let bookingId = generateBookingId ()

                let tickets =
                    uniqueSeats
                    |> List.map (fun (row, col) ->
                        let seat = seats[row, col]

                        createTicket
                            bookingId
                            seat.SeatCode
                            showDate
                            showtime
                            customerName
                    )

                tickets |> List.iter saveTicket
                tickets |> List.iter displayTicket

                Some tickets

