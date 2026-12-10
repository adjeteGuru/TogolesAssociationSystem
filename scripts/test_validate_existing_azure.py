import contextlib
import importlib.util
import io
import os
import pathlib
import unittest
from unittest import mock

spec = importlib.util.spec_from_file_location("validator", pathlib.Path(__file__).with_name("validate-existing-azure.py"))
validator = importlib.util.module_from_spec(spec)
spec.loader.exec_module(validator)

ENVIRONMENT = {
    "EXPECTED_SUBSCRIPTION_ID": "subscription", "RESOURCE_GROUP_NAME": "group",
    "API_APP_NAME": "api", "FUNCTION_APP_NAME": "function", "STORAGE_ACCOUNT_NAME": "static",
    "SQL_SERVER_NAME": "original", "SQL_DATABASE_NAME": "members",
}
CONNECTION = "Server=tcp:original.database.windows.net,1433;Initial Catalog=members;Password=secret;"


def response(*args):
    if args[:2] == ("account", "show"):
        return {"id": "subscription"}
    if args[:2] == ("group", "exists"):
        return True
    if args[:3] == ("sql", "server", "show"):
        return {"fullyQualifiedDomainName": "original.database.windows.net"}
    if args[:4] == ("webapp", "config", "appsettings", "list"):
        return [{"name": "ConnectionStrings__WebConnectionString", "value": CONNECTION}]
    if args[:4] == ("storage", "blob", "service-properties", "show"):
        return {"staticWebsite": {"enabled": True}}
    return {}


class ValidatorTests(unittest.TestCase):
    def test_connection_target(self):
        validator.validate_connection_string(CONNECTION, "original.database.windows.net", "members")
        validator.validate_connection_string("Data Source=original.database.windows.net;Database=members", "original.database.windows.net", "members")
        for value in (CONNECTION.replace("original.database", "other.database"), CONNECTION.replace("members", "other"), CONNECTION + "Database=other;", "@Microsoft.KeyVault(SecretUri=https://example)"):
            with self.subTest(value=value), self.assertRaises(ValueError):
                validator.validate_connection_string(value, "original.database.windows.net", "members")

    def test_valid_existing_environment(self):
        with mock.patch.dict(os.environ, ENVIRONMENT), mock.patch.object(validator, "az_json", side_effect=response) as az, contextlib.redirect_stdout(io.StringIO()) as output:
            validator.main()
        self.assertNotIn("secret", output.getvalue())
        self.assertEqual(9, az.call_count)

    def test_fails_closed_for_wrong_subscription_or_missing_group(self):
        for replacement in ({"id": "wrong"}, False):
            def failing_response(*args):
                if replacement is False and args[:2] == ("group", "exists"):
                    return False
                if isinstance(replacement, dict) and args[:2] == ("account", "show"):
                    return replacement
                return response(*args)
            with self.subTest(replacement=replacement), mock.patch.dict(os.environ, ENVIRONMENT), mock.patch.object(validator, "az_json", side_effect=failing_response), self.assertRaises(ValueError):
                validator.main()

    def test_fails_when_static_website_disabled(self):
        def disabled(*args):
            if args[:4] == ("storage", "blob", "service-properties", "show"):
                return {"staticWebsite": {"enabled": False}}
            return response(*args)
        with mock.patch.dict(os.environ, ENVIRONMENT), mock.patch.object(validator, "az_json", side_effect=disabled), self.assertRaises(ValueError):
            validator.main()


if __name__ == "__main__":
    unittest.main()