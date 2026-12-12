
module SeatLayout

// Represents the status of a cinema seat
type SeatStatus =
    | Available
    | Reserved

// Represents one seat
type Seat = {
    Row: int
    Column: int
    SeatCode: string
    Status: SeatStatus
}

// Cinema dimensions
let totalRows = 5
let totalColumns = 6

// Convert row index to a letter
let rowToLetter row =
    string (char (int 'A' + row))

// Create the cinema seating layout
let createSeats () =
    Array2D.init totalRows totalColumns (fun row col ->
        {
            Row = row
            Column = col
            SeatCode = sprintf "%s%d" (rowToLetter row) (col + 1)
            Status = Available
        }
    )

// Check if a seat exists
let isValidSeat row col =
    row >= 0 &&
    row < totalRows &&
    col >= 0 &&
    col < totalColumns

// Get a specific seat
let getSeat (seats: Seat[,]) row col =
    if isValidSeat row col then
        Some seats[row, col]
    else
        None

// Check if a seat is available
let isSeatAvailable (seats: Seat[,]) row col =
    match getSeat seats row col with
    | Some seat -> seat.Status = Available
    | None -> false

// Reserve a seat
let reserveSeat (seats: Seat[,]) row col =
    if not (isValidSeat row col) then
        false
    elif seats[row, col].Status = Reserved then
        false
    else
        seats[row, col] <- {
            seats[row, col] with Status = Reserved
        }
        true

// Display all seats in the console
let displaySeats (seats: Seat[,]) =
    printfn "\n ========== CINEMA SEATS =========="
    printfn "             SCREEN"
    printfn "----------------------------------"

    for row in 0 .. totalRows - 1 do
        for col in 0 .. totalColumns - 1 do

            let seat = seats[row, col]

            let status =
                match seat.Status with
                | Available -> "A"
                | Reserved -> "R"

            printf "[%s:%s] " seat.SeatCode status

        printfn ""

    printfn "-----------------------------------"
    printfn "A = Available | R = Reserved"
