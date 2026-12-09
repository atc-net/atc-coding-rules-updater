#!/usr/bin/env bash

echo "Updating atc-coding-rules-updater tool to newest version"
dotnet tool update -g atc-coding-rules-updater --ignore-failed-sources

currentPath=$(pwd)
jsonPath="$currentPath/atc-coding-rules-updater.json"

echo "Running atc-coding-rules-updater to fetch updated rulesets and configurations"
atc-coding-rules-updater run -p "$currentPath" --options-path "$jsonPath" --verbose
