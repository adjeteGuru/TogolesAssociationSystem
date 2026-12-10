#!/usr/bin/env python3
"""Fail closed before deploying to the existing production environment."""

import json
import os
import re
import shutil
import subprocess
import sys


def az_json(*args):
    executable = shutil.which("az")
    if not executable:
        raise ValueError("The Azure CLI is not available.")
    result = subprocess.run(
        [executable, *args, "--output", "json", "--only-show-errors"],
        capture_output=True, text=True, check=False,
    )
    if result.returncode:
        raise ValueError(f"Azure could not verify {' '.join(args[:3])}.")
    try:
        return json.loads(result.stdout)
    except json.JSONDecodeError as exc:
        raise ValueError("Azure returned an invalid response.") from exc


def validate_connection_string(value, expected_server, expected_database):
    # Read only the server and database attributes; never print the secret value.
    def attribute(names):
        pattern = r"(?:^|;)\s*(?:" + "|".join(names) + r")\s*=\s*([^;]*)"
        matches = re.findall(pattern, value, flags=re.IGNORECASE)
        if len(matches) != 1:
            raise ValueError("The API SQL connection string has missing or ambiguous target attributes.")
        return matches[0].strip()

    server = attribute(["server", "data source", "address", "addr", "network address"])
    database = attribute(["initial catalog", "database"])
    server = re.sub(r"^tcp:", "", server, flags=re.IGNORECASE).strip()
    server = re.sub(r",\s*1433$", "", server).strip()
    if server.casefold() != expected_server.casefold() or database.casefold() != expected_database.casefold():
        raise ValueError("The API SQL target does not match the explicitly approved production server and database.")


def main():
    subscription = os.environ["EXPECTED_SUBSCRIPTION_ID"]
    group = os.environ["RESOURCE_GROUP_NAME"]
    api = os.environ["API_APP_NAME"]
    function = os.environ["FUNCTION_APP_NAME"]
    storage = os.environ["STORAGE_ACCOUNT_NAME"]
    server = os.environ["SQL_SERVER_NAME"]
    database = os.environ["SQL_DATABASE_NAME"]

    if az_json("account", "show").get("id", "").casefold() != subscription.casefold():
        raise ValueError("The service connection is targeting the wrong Azure subscription.")
    if not az_json("group", "exists", "--name", group):
        raise ValueError("The resource group does not exist. This pipeline does not create infrastructure.")
    az_json("webapp", "show", "--resource-group", group, "--name", api)
    az_json("functionapp", "show", "--resource-group", group, "--name", function)
    az_json("storage", "account", "show", "--resource-group", group, "--name", storage)
    sql = az_json("sql", "server", "show", "--resource-group", group, "--name", server)
    az_json("sql", "db", "show", "--resource-group", group, "--server", server, "--name", database)
    fqdn = sql.get("fullyQualifiedDomainName", "")
    if fqdn.casefold() != (server + ".database.windows.net").casefold():
        raise ValueError("The approved SQL server has an unexpected hostname.")
    settings = az_json("webapp", "config", "appsettings", "list", "--resource-group", group, "--name", api)
    values = [item.get("value") for item in settings if item.get("name", "").casefold() == "connectionstrings__webconnectionstring"]
    if len(values) != 1 or not isinstance(values[0], str):
        raise ValueError("The API's SQL app setting is missing or ambiguous.")
    validate_connection_string(values[0], fqdn, database)
    properties = az_json("storage", "blob", "service-properties", "show", "--account-name", storage, "--auth-mode", "login")
    if not (properties.get("staticWebsite") or {}).get("enabled"):
        raise ValueError("The approved storage account does not have static website hosting enabled.")
    print(f"Validated existing targets: {api}, {function}, {storage}, {server}/{database}.")
    print("The pipeline will not provision infrastructure, rewrite connection settings, or run SQL migrations.")


if __name__ == "__main__":
    try:
        main()
    except (ValueError, KeyError, OSError) as error:
        print(f"##vso[task.logissue type=error]{error}", file=sys.stderr)
        sys.exit(1)