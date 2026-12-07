# Søgetests – opgave 2

Kørt mod labbens MongoDB-testdata med `mongosh --quiet --file /scripts/lecture05/search.js`.
Alle tidspunkter er UTC.

| Test | Resultat |
| --- | --- |
| Nørreport → Airport, 2. oktober 2026, 06:00–07:00 | LAB05-T-OK |
| Samme søgning med slut 06:20 | [] |
| Samme søgning med start 06:20 | LAB05-T-OK |
| Airport → Nørreport, 06:00–07:00 | LAB05-T-E |
| Nørreport → Airport, 3. oktober, 06:00–07:00 | LAB05-T-F |
| Destination STOP-NO-MATCH | [] |
| Slut lig med start | Afvist |
| Slut før start | Afvist |
| Tomt stop-ID | Afvist |

Den normale søgning returnerede afgang 06:20, ankomst 06:40,
pris 36.00 DKK og 10 ledige pladser.

Søgningen ændrer ikke data. `$unwind` folder afgangene ud i forespørgslens
mellemresultat, så status og tidspunkt kontrolleres på samme afgang.

## Dokumentgrænse og aflysning

Et dokument dækker én by, rute, stopretning og servicedato. Det samler pris og afgange til det stoppar, søgningen læser. En afgang kan derfor optræde i flere dokumenter. Med ét dokument pr. afgang og stoppar kunne søgningen filtrere direkte uden `$unwind`, men pris- og rutedata ville blive gentaget for hver afgang.

Aflysningstesten satte `LAB05-T-OK` til `Cancelled` i begge kopier via `updateMany` og `arrayFilters`. Begge søgninger blev tomme. Testen gendanner fixturens status bagefter. En ændring er atomisk pr. dokument, så en produktionsprojektion skal kunne genafspille en kildehændelse, hvis opdateringen af kopier afbrydes.

Alle ni eksisterende søge- og inputtests samt aflysningstesten bestod på MongoDB 8.
