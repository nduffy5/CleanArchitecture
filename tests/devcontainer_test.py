"""
TDD tests for .devcontainer/devcontainer.json acceptance criteria.

Acceptance Criteria:
- `image` field is `mcr.microsoft.com/devcontainers/dotnet:1-10.0-bookworm`
- A `features` block includes `ghcr.io/devcontainers/features/node:1` with `version: '22'`
- Docker-in-Docker is NOT required in this step
"""

import json
import re
import sys
import unittest
from pathlib import Path

DEVCONTAINER_PATH = Path(__file__).parent.parent / ".devcontainer" / "devcontainer.json"


def strip_jsonc_comments(text: str) -> str:
    """Strip single-line // comments from JSONC text."""
    # Remove single-line comments (// ...) but not inside strings
    result = re.sub(r'//[^\n]*', '', text)
    return result


def load_devcontainer() -> dict:
    raw = DEVCONTAINER_PATH.read_text(encoding="utf-8")
    cleaned = strip_jsonc_comments(raw)
    return json.loads(cleaned)


class TestDevcontainerImage(unittest.TestCase):
    def setUp(self):
        self.config = load_devcontainer()

    def test_image_field_exists(self):
        """The devcontainer.json must have an 'image' field."""
        self.assertIn("image", self.config, "devcontainer.json must have an 'image' field")

    def test_image_is_dotnet_10_bookworm(self):
        """The image must be the official .NET 10 devcontainer image on Bookworm."""
        expected_image = "mcr.microsoft.com/devcontainers/dotnet:1-10.0-bookworm"
        actual_image = self.config.get("image", "")
        self.assertEqual(
            actual_image,
            expected_image,
            f"Expected image '{expected_image}', got '{actual_image}'"
        )

    def test_image_is_not_python(self):
        """The image must NOT be a Python image."""
        actual_image = self.config.get("image", "")
        self.assertNotIn(
            "python",
            actual_image.lower(),
            f"Image must not be a Python image, got '{actual_image}'"
        )

    def test_image_is_not_bullseye(self):
        """The image must NOT use Bullseye (Debian 11); use Bookworm (Debian 12)."""
        actual_image = self.config.get("image", "")
        self.assertNotIn(
            "bullseye",
            actual_image.lower(),
            f"Image must not use Bullseye, got '{actual_image}'"
        )

    def test_image_uses_bookworm(self):
        """The image must use Bookworm (Debian 12)."""
        actual_image = self.config.get("image", "")
        self.assertIn(
            "bookworm",
            actual_image.lower(),
            f"Image must use Bookworm, got '{actual_image}'"
        )


class TestDevcontainerFeatures(unittest.TestCase):
    def setUp(self):
        self.config = load_devcontainer()

    def test_features_block_exists(self):
        """The devcontainer.json must have a 'features' block."""
        self.assertIn("features", self.config, "devcontainer.json must have a 'features' block")

    def test_node_feature_present(self):
        """The features block must include the Node.js feature."""
        features = self.config.get("features", {})
        node_feature_key = "ghcr.io/devcontainers/features/node:1"
        self.assertIn(
            node_feature_key,
            features,
            f"Features must include '{node_feature_key}', found: {list(features.keys())}"
        )

    def test_node_feature_version_22(self):
        """The Node.js feature must specify version 22."""
        features = self.config.get("features", {})
        node_feature_key = "ghcr.io/devcontainers/features/node:1"
        node_config = features.get(node_feature_key, {})
        actual_version = str(node_config.get("version", ""))
        self.assertEqual(
            actual_version,
            "22",
            f"Node.js feature must have version '22', got '{actual_version}'"
        )

    def test_no_docker_in_docker(self):
        """Docker-in-Docker should NOT be added in this step."""
        features = self.config.get("features", {})
        dind_keys = [k for k in features if "docker-in-docker" in k]
        self.assertEqual(
            len(dind_keys),
            0,
            f"Docker-in-Docker should not be present in this step, found: {dind_keys}"
        )


if __name__ == "__main__":
    unittest.main(verbosity=2)
