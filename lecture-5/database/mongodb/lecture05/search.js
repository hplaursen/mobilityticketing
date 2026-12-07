const m = db.getSiblingDB("mobility");

function search(cityId, fromStopId, toStopId, start, end) {
  // Afvis manglende eller tomme ID'er, før vi spørger databasen.
  for (const value of [cityId, fromStopId, toStopId]) {
    if (typeof value !== "string" || value.trim() === "") {
      throw new Error("By og stoppesteder skal være ikke-tomme tekster.");
    }
  }
  if (!(start instanceof Date) || !(end instanceof Date) ||
      !Number.isFinite(start.getTime()) || !Number.isFinite(end.getTime()) ||
      end <= start) {
    throw new Error("Start og slut skal være gyldige datoer, og slut skal være efter start.");
  }

  // En aggregation er en kæde af trin. Hvert trin arbejder videre på
  // resultatet fra det forrige; de gemte dokumenter bliver ikke ændret.
  return m.journey_search.aggregate([
    // 1. Find rejsedokumenterne for præcis denne by og dette stoppar.
    { $match: { cityId, fromStopId, toStopId } },

    // 2. Fold listen departures ud: Et dokument med fire afgange bliver
    // til fire midlertidige dokumenter, hvert med én afgang og rejsens felter.
    { $unwind: "$departures" },

    // 3. Nu skal SAMME afgang opfylde både status- og tidskravet.
    // $gte betyder >= (start tæller med), $lt betyder < (slut tæller ikke med).
    { $match: {
      "departures.status": "Scheduled",
      "departures.departureUtc": { $gte: start, $lt: end },
    } },

    // 4. Form resultatet. 1 beholder et felt; 0 udelader det.
    // "$departures.tripId" henter værdien fra den udfoldede afgang.
    { $project: {
      _id: 0,
      cityId: 1,
      routeId: 1,
      fromStopId: 1,
      toStopId: 1,
      tripId: "$departures.tripId",
      departureUtc: "$departures.departureUtc",
      arrivalUtc: "$departures.arrivalUtc",
      availableSeats: "$departures.availableSeats",
      price: 1,
      currency: 1,
    } },

    // 5. Tidligste afgang først. 1 betyder stigende rækkefølge.
    { $sort: { departureUtc: 1 } },
  ]).toArray(); // Saml resultaterne i et JavaScript-array; ingen fund giver [].
}

const start = ISODate("2026-10-02T06:00:00Z");
const end = ISODate("2026-10-02T07:00:00Z");
printjson(search("CPH", "STOP-NORREPORT", "STOP-AIRPORT", start, end));

// Opgavens søgetests: Sammenlign de fundne tripId'er med de forventede.
const cases = [
  ["Normal søgning", "STOP-NORREPORT", "STOP-AIRPORT", start, end, ["LAB05-T-OK"]],
  ["Slut kl. 06:20", "STOP-NORREPORT", "STOP-AIRPORT", start, ISODate("2026-10-02T06:20:00Z"), []],
  ["Start kl. 06:20", "STOP-NORREPORT", "STOP-AIRPORT", ISODate("2026-10-02T06:20:00Z"), end, ["LAB05-T-OK"]],
  ["Modsat retning", "STOP-AIRPORT", "STOP-NORREPORT", start, end, ["LAB05-T-E"]],
  ["Den 3. oktober", "STOP-NORREPORT", "STOP-AIRPORT", ISODate("2026-10-03T06:00:00Z"), ISODate("2026-10-03T07:00:00Z"), ["LAB05-T-F"]],
  ["Ukendt destination", "STOP-NORREPORT", "STOP-NO-MATCH", start, end, []],
];
for (const [name, from, to, fromTime, toTime, expected] of cases) {
  const actual = search("CPH", from, to, fromTime, toTime).map(result => result.tripId);
  if (JSON.stringify(actual) !== JSON.stringify(expected)) {
    throw new Error(`${name}: forventede ${JSON.stringify(expected)}, fik ${JSON.stringify(actual)}`);
  }
  print(`OK: ${name}`);
}

// Ugyldigt input skal give en fejl, før forespørgslen bliver kørt.
for (const [name, from, fromTime, toTime] of [
  ["Slut lig med start", "STOP-NORREPORT", start, start],
  ["Slut før start", "STOP-NORREPORT", end, start],
  ["Tomt stop-ID", "", start, end],
]) {
  let rejected = false;
  try {
    search("CPH", from, "STOP-AIRPORT", fromTime, toTime);
  } catch (error) {
    rejected = true;
  }
  if (!rejected) throw new Error(`${name}: ugyldigt input blev accepteret`);
  print(`OK: ${name} afvist`);
}

// A cancellation must update the copies in both stop-pair documents.
const copies = { _id: { $in: ["LAB05:A", "LAB05:C"] }, "departures.tripId": "LAB05-T-OK" };
const options = { arrayFilters: [{ "trip.tripId": "LAB05-T-OK" }] };
const setStatus = status => m.journey_search.updateMany(copies,
  { $set: { "departures.$[trip].status": status } }, options);
try {
  const change = setStatus("Cancelled");
  if (change.modifiedCount !== 2 ||
      ["STOP-AIRPORT", "STOP-CENTRAL"].some(to => search("CPH", "STOP-NORREPORT", to, start, end).length)) {
    throw new Error("A cancelled departure remained visible in a stop-pair search.");
  }
  print("OK: aflysning opdaterede begge kopier og fjernede afgangen fra begge søgninger");
} finally {
  setStatus("Scheduled");
}
