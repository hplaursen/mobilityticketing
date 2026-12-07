const m = db.getSiblingDB("mobility");

// Forsøg 1: Dato som tekst. Forventet: valideringsfejl 121.
// const invalid = m.journey_search.findOne({ _id: "LAB05:A" });
// invalid._id = "LAB05:INVALID-DATE";
// invalid.departures[0].departureUtc = "2026-10-02T06:20:00Z";
// m.journey_search.insertOne(invalid);

// Forsøg 2: Negative ledige pladser. Forventet: valideringsfejl 121.
// const invalid = m.journey_search.findOne({ _id: "LAB05:A" });
// invalid._id = "LAB05:INVALID-SEATS";
// invalid.departures[0].availableSeats = NumberInt(-1);
// m.journey_search.insertOne(invalid);

// Forsøg 3: Gyldig kopi. Originalen ændres ikke.
const valid = m.journey_search.findOne({ _id: "LAB05:A" });
valid._id = "LAB05:VALID-TEST";
printjson(m.journey_search.insertOne(valid));

// Fjern kun testkopien igen, så den ikke påvirker senere søgninger.
printjson(m.journey_search.deleteOne({ _id: "LAB05:VALID-TEST" }));
