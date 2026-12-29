using static PictureFrame.Condition;
using static PictureFrame.Kind;

namespace PictureFrame;

public sealed class Demo : IInventoryLookup
{
    public Task<IReadOnlyList<Artwork>> LoadAsync() => Task.FromResult<IReadOnlyList<Artwork>>([
        new("Stillwater at Dusk", "Ada Mercer", 24, 12, "Giclée on paper", "Walnut", 0, 2024,
            "Printed with pigment inks on cotton rag paper.", new(50, 5, [
                new("SW-104", Numbered, 3, Sold, "Delivered", "Dec 14  ·  Collected at the gallery",
                    "Nov 09  ·  Received from the print studio", "Studio packing list 14"),
                new("SW-109", Proof, 3, Available, "Flat file A2", "Dec 18  ·  Proof received from the artist",
                    "Dec 11  ·  Artist signed the proof", "Signed proof sheet P-03"),
                new("SW-115", Numbered, 12, Reserved, "Hold rack 1", "Dec 21  ·  Set aside for pickup",
                    "Nov 22  ·  Received unframed", "Studio packing list 18"),
                new("SW-118", Numbered, 19, Available, "East wall", "Dec 22  ·  Moved to the east display",
                    "Dec 19  ·  Mounted in a walnut frame", "Workshop ticket W-11")
            ])),
        new("The Northern Pass", "Hollis Vale", 30, 15, "Lithograph", "Black ash", 1, 2021,
            "Stone lithograph pulled in three colors.", new(75, 8, [
                new("NP-256", Numbered, 8, Available, "Flat file B4", "Dec 12  ·  Inspected and filed",
                    "Nov 03  ·  Inspected on arrival", "Delivery slip L-08"),
                new("NP-271", Proof, 2, Reserved, "Hold rack 2", "Dec 19  ·  Awaiting framing",
                    "Dec 02  ·  Received from the artist", null)
            ])),
        new("Amber Ridge", "Mira Bell", 20, 10, "Woodcut", "Natural oak", 2, 2025,
            "Hand printed from two cherry blocks.", new(30, 3, [
                new("AR-301", Numbered, 1, Available, "West wall", "Dec 17  ·  Hung for winter exhibition",
                    "Dec 09  ·  Fitted in an oak frame", "Workshop ticket W-18"),
                new("AR-345", Numbered, 21, Sold, "Shipped", "Dec 20  ·  Dispatched",
                    "Dec 16  ·  Packed for shipment", "Packing slip A-21")
            ])),
        new("Before the Tide", "Ada Mercer", 28, 14, "Giclée on paper", "White maple", 3, 2023,
            "Pigment print on textured watercolor paper.", new(100, 10, [
                new("BT-427", Proof, 4, Available, "Flat file A1", "Dec 16  ·  Signed by the artist",
                    "Dec 06  ·  Proof delivered unsigned", null),
                new("BT-455", Numbered, 36, Available, "North wall", "Dec 20  ·  Framed and hung",
                    "Nov 27  ·  Received from the print studio", "Delivery slip T-36")
            ]))
    ]);
}
