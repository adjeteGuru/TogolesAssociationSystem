#!/usr/bin/env python3
"""Reject incompatible Flex Consumption function packages before deployment."""

import json
import os
import re
import shutil
import subprocess
import sys


def validate(runtime_config, site):
    options = runtime_config.get("runtimeOptions") or {}
    tfm = options.get("tfm", "")
    match = re.fullmatch(r"net(\d+)\.(\d+)", tfm)
    if not match:
        raise ValueError("The published Functions package has an unknown target framework.")
    expected_version = ".".join(match.groups())
    properties = site.get("properties") or site
    runtime = (properties.get("functionAppConfig") or {}).get("runtime") or {}
    if runtime.get("name", "").casefold() != "dotnet-isolated" or runtime.get("version") != expected_version:
        raise ValueError(f"The published Functions package targets {tfm}, but the Azure Flex runtime does not match dotnet-isolated {expected_version}.")
    print(f"Validated Functions package target {tfm} against the existing Azure Flex runtime.")


def main():
    executable = shutil.which("az")
    if not executable:
        raise ValueError("The Azure CLI is not available.")
    with open(os.environ["FUNCTION_RUNTIME_CONFIG"], encoding="utf-8") as file:
        runtime_config = json.load(file)
    result = subprocess.run(
        [executable, "functionapp", "show", "--resource-group", os.environ["RESOURCE_GROUP_NAME"],
         "--name", os.environ["FUNCTION_APP_NAME"], "--output", "json", "--only-show-errors"],
        capture_output=True, text=True, check=False,
    )
    if result.returncode:
        raise ValueError("Could not read the Function App runtime configuration.")
    validate(runtime_config, json.loads(result.stdout))


if __name__ == "__main__":
    try:
        main()
    except (ValueError, KeyError, OSError) as error:
        print(f"##vso[task.logissue type=error]{error}", file=sys.stderr)
        sys.exit(1)