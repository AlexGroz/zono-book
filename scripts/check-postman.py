import json
import sys
import pathlib

import jsonschema

collection_path = pathlib.Path(sys.argv[1])
default_schema = collection_path.parent / "postman-collection-v2.1.schema.json"
schema_path = pathlib.Path(sys.argv[2]) if len(sys.argv) > 2 else default_schema

if not schema_path.exists():
    print(f"schema not found: {schema_path}", file=sys.stderr)
    sys.exit(2)

collection = json.loads(collection_path.read_text(encoding="utf-8"))
schema = json.loads(schema_path.read_text(encoding="utf-8"))

validator_class = jsonschema.validators.validator_for(schema)
validator = validator_class(schema)
errors = sorted(validator.iter_errors(collection), key=lambda e: list(e.absolute_path))

if not errors:
    print("VALID: collection matches Postman v2.1 schema")
    sys.exit(0)

print("INVALID:", len(errors), "error(s)")
for error in errors[:15]:
    path = "/".join(str(p) for p in error.absolute_path) or "<root>"
    print(f"  at {path}: {error.message[:300]}")
sys.exit(1)
