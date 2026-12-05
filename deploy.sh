#!/usr/bin/env bash
set -euo pipefail

git pull --ff-only
docker compose up --build -d --remove-orphans
docker image prune -f
