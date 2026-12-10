import contextlib
import importlib.util
import io
import pathlib
import unittest

spec = importlib.util.spec_from_file_location("runtime_validator", pathlib.Path(__file__).with_name("validate-function-runtime.py"))
validator = importlib.util.module_from_spec(spec)
spec.loader.exec_module(validator)


class FunctionRuntimeTests(unittest.TestCase):
    def test_matching_runtime(self):
        site = {"properties": {"functionAppConfig": {"runtime": {"name": "dotnet-isolated", "version": "10.0"}}}}
        with contextlib.redirect_stdout(io.StringIO()):
            validator.validate({"runtimeOptions": {"tfm": "net10.0"}}, site)

    def test_mismatch_and_missing_runtime_are_rejected(self):
        for site in (
            {"properties": {"functionAppConfig": {"runtime": {"name": "dotnet-isolated", "version": "10.0"}}}},
            {},
            {"functionAppConfig": {"runtime": {"name": "node", "version": "8.0"}}},
        ):
            with self.subTest(site=site), self.assertRaises(ValueError):
                validator.validate({"runtimeOptions": {"tfm": "net8.0"}}, site)

    def test_unknown_framework_is_rejected(self):
        with self.assertRaises(ValueError):
            validator.validate({"runtimeOptions": {"tfm": "netstandard2.0"}}, {})


if __name__ == "__main__":
    unittest.main()