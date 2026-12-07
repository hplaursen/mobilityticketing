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
