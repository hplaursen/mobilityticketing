# MobilityTicketing: Lecture 5 starter

Add MongoDB support for journey search. You need Docker Desktop with Compose. Start both databases from this directory:

```bash
docker compose up -d
docker compose ps
```

PostgreSQL is available at `localhost:5432` (database, user, and password: `mobility`). MongoDB is available at `localhost:27017`. MongoDB setup and query templates are in `database/mongodb/lecture05/`.

Stop the databases:

```bash
docker compose down
```

For the hand-in, start only MongoDB and reset the lab documents before running the search, cancellation and validation checks.

```sh
docker compose up -d --wait mongo
docker compose exec -T mongo mongosh --quiet --file /scripts/lecture05/reset.js
docker compose exec -T mongo mongosh --quiet --file /scripts/lecture05/search.js
docker compose exec -T mongo mongosh --quiet --file /scripts/lecture05/validation.js
```

See the [document model and results](database/mongodb/lecture05/search-results.md).
