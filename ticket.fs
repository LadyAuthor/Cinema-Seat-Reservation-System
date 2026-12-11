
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