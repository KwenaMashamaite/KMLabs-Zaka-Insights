const fs = require("node:fs");
const path = require("node:path");

const versionFilePath = path.join(__dirname, "VERSION");
const version = fs.readFileSync(versionFilePath, "utf8").trim();
const semanticVersionPattern = /^\d+\.\d+\.\d+(?:-[0-9A-Za-z][0-9A-Za-z.-]*)?$/;

if (!semanticVersionPattern.test(version)) {
  throw new Error(`The mobile VERSION file must contain a semantic version. Received: ${version}`);
}

module.exports = ({ config }) => ({
  ...config,
  version,
});
