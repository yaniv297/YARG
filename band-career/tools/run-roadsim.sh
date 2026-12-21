#!/usr/bin/env bash
# RoadSim: many careers on the road, written to a report. Runs on its own; read only the report afterwards.
# Usage: bash band-career/tools/run-roadsim.sh [years] [seeds] [threads] [policies, or "people" for the seven personalities]  (progress goes to stderr, one line per career)
set -e
cd "$(dirname "$0")/GigSim"
YEARS=${1:-8}
SEEDS=${2:-12}
THREADS=${3:-6}
POLICIES=${4:-home,offers,uk,europe,america,festivals,all}
STAMP=$(date +%Y-%m-%d-%H%M)
dotnet build -c Release -v q >/dev/null
OUT=../../reports/roadsim-$STAMP.md
dotnet bin/Release/net10.0/GigSim.dll road --scenes indie,punk,metal,folk,pop \
  --policies "$POLICIES" --years "$YEARS" --seeds "$SEEDS" --threads "$THREADS" --out "$OUT" >/dev/null
echo "done: band-career/reports/roadsim-$STAMP.md"
