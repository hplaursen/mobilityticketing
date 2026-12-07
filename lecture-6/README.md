# MobilityTicketing Lecture 6

From this directory, start the databases and reset the search fixture. Docker Compose and .NET 8 are required. If port 6379 is in use, run `export LAB_REDIS_PORT=16379` before starting Compose and the app.

```sh
docker compose up -d --wait mongo redis
docker compose exec -T mongo mongosh --quiet --file /scripts/lecture05/reset.js
dotnet build database/redis/lecture06/CacheLab
cache() { dotnet run --no-build --project database/redis/lecture06/CacheLab -- "$@"; }
cache invalidate
cache search
cache search
docker compose exec -T mongo mongosh --quiet --file /scripts/lecture05/updates.js.example
cache search
cache invalidate
cache search
cache search
```

Run the commands together to see the old result within the 30-second TTL. The update cancels the fixture trip in both copies. With that fixture reset again, run:

```sh
docker compose exec -T mongo mongosh --quiet --file /scripts/lecture05/reset.js
cache invalidate
cache concurrent
docker compose stop redis
cache search
docker compose start redis
cache search
docker compose down
```

See the [results and cache policy](docs/evidence/lecture06/README.md).
