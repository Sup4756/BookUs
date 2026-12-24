#!/bin/sh
set -eu
# Append missing packaged covers; never overwrite a persistent upload.
mkdir -p "$Media__RootPath/images"
cp -a -n /app/seed-images/. "$Media__RootPath/images/"
exec dotnet /app/BookUs.Api.dll "$@"
