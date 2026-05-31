#!/bin/sh
set -e

npm install

npx prisma generate

npx prisma migrate deploy

npx prisma db seed

exec npx tsx watch src/index.ts