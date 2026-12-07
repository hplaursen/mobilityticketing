-- Parameters: {"p0":"revised"}
SELECT m."FromUtc", m."PublishedAt", m."Rows", m."ToUtc"
FROM (
    SELECT from_utc AS "FromUtc", to_utc AS "ToUtc",
           published_utc AS "PublishedAt", rows::text AS "Rows"
    FROM lab07.published_plans WHERE id = @p0
) AS m
LIMIT 2