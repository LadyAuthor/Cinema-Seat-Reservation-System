
module Ticket

open System

type BookingStatus =
    | Confirmed
    | Cancelled
    | Expired

type Ticket = {
    BookingId: string
    TicketId: string
    SeatCode: string
    ShowDate: DateTime
    Showtime: string
    CustomerName: string
    Status: BookingStatus
    BookingTime: DateTime
}

let generateBookingId () : string =
    "BKG-" + Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant()

let generateTicketId () : string =
    "TKT-" + Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant()

let createTicket
    (bookingId: string)
    (seatCode: string)
    (showDate: DateTime)
    (showtime: string)
    (customerName: string)
    : Ticket =

    {
        BookingId = bookingId
        TicketId = generateTicketId ()
        SeatCode = seatCode
        ShowDate = showDate.Date
        Showtime = showtime
        CustomerName = customerName
        Status = Confirmed
        BookingTime = DateTime.Now
    }

let bookingStatusToString (status: BookingStatus) : string =
    match status with
    | Confirmed -> "Confirmed"
    | Cancelled -> "Cancelled"
    | Expired -> "Expired"

let displayTicket (ticket: Ticket) : unit =
    printfn "\n========== CINEMA TICKET =========="
    printfn "Booking ID: %s" ticket.BookingId
    printfn "Ticket ID: %s" ticket.TicketId
    printfn "Customer Name: %s" ticket.CustomerName
    printfn "Seat: %s" ticket.SeatCode
    printfn "Show Date: %s" (ticket.ShowDate.ToString("dd MMM yyyy"))
    printfn "Showtime: %s" ticket.Showtime
    printfn "Status: %s" (bookingStatusToString ticket.Status)
    printfn "Booking Time: %s" (ticket.BookingTime.ToString("yyyy-MM-dd HH:mm:ss"))
    printfn "==================================="
