
module FileManager

open System
open System.IO
open System.Globalization
open Ticket

let fileName = "tickets.txt"

let statusToString (status: BookingStatus) : string =
    match status with
    | Confirmed -> "Confirmed"
    | Cancelled -> "Cancelled"
    | Expired -> "Expired"

let stringToStatus (status: string) : BookingStatus option =
    match status with
    | "Confirmed" -> Some Confirmed
    | "Cancelled" -> Some Cancelled
    | "Expired" -> Some Expired
    | _ -> None

let private parseDate (value: string) =
    DateTime.ParseExact(
        value,
        "yyyy-MM-dd",
        CultureInfo.InvariantCulture
    )

let private parseDateTime (value: string) =
    DateTime.ParseExact(
        value,
        "yyyy-MM-dd HH:mm:ss",
        CultureInfo.InvariantCulture
    )

let ticketToLine (ticket: Ticket) =
    String.Join(
        "|",
        [|
            "TICKET"
            ticket.BookingId
            ticket.TicketId
            ticket.SeatCode
            ticket.ShowDate.ToString("yyyy-MM-dd")
            ticket.Showtime
            ticket.CustomerName
            statusToString ticket.Status
            ticket.BookingTime.ToString("yyyy-MM-dd HH:mm:ss")
        |]
    )

let saveTicket (ticket: Ticket) =
    File.AppendAllText(
        fileName,
        ticketToLine ticket + Environment.NewLine
    )

let saveCancellationEvent (bookingId: string) =
    let eventLine =
        String.Join(
            "|",
            [|
                "EVENT"
                "CANCELLED"
                bookingId
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
            |]
        )

    File.AppendAllText(
        fileName,
        eventLine + Environment.NewLine
    )

let readTickets () =
    if File.Exists(fileName) then
        File.ReadAllLines(fileName) |> Array.toList
    else
        []

let readAllTickets () =
    let lines = readTickets ()

    let cancellationEvents =
        lines
        |> List.choose (fun line ->
            let parts = line.Split('|')

            if parts.Length = 4 &&
               parts[0] = "EVENT" &&
               parts[1] = "CANCELLED" then
                Some(parts[2], parts[3])
            else
                None
        )

    let tickets =
        lines
        |> List.choose (fun line ->
            let parts = line.Split('|')

            try
                // New format: TICKET|BookingId|TicketId|Seat|Date|Time|Customer|Status|BookingTime
                if parts.Length = 9 && parts[0] = "TICKET" then
                    match stringToStatus parts[7] with
                    | Some bookingStatus ->
                        Some {
                            BookingId = parts[1]
                            TicketId = parts[2]
                            SeatCode = parts[3]
                            ShowDate = parseDate parts[4]
                            Showtime = parts[5]
                            CustomerName = parts[6]
                            Status = bookingStatus
                            BookingTime = parseDateTime parts[8]
                        }
                    | None -> None

                // Old format: BookingId|TicketId|Seat|Date|Time|Customer|Status
                elif parts.Length = 7 then
                    match stringToStatus parts[6] with
                    | Some bookingStatus ->
                        Some {
                            BookingId = parts[0]
                            TicketId = parts[1]
                            SeatCode = parts[2]
                            ShowDate = parseDate parts[3]
                            Showtime = parts[4]
                            CustomerName = parts[5]
                            Status = bookingStatus
                            BookingTime = DateTime.MinValue
                        }
                    | None -> None
                else
                    None
            with
            | _ -> None
        )

    tickets
    |> List.map (fun ticket ->
        let wasCancelled =
            cancellationEvents
            |> List.exists (fun (bookingId, _) ->
                String.Equals(
                    bookingId,
                    ticket.BookingId,
                    StringComparison.OrdinalIgnoreCase
                )
            )

        if wasCancelled then
            { ticket with Status = Cancelled }
        else
            ticket
    )
