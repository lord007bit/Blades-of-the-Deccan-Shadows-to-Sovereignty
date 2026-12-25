# Asset License Register

This register records the license terms associated with manifest entries. Add the exact license label used in `ASSET_MANIFEST.md` before committing an asset. Human-approved Mixamo/commercial entries do not bypass provenance logging or file-size checks.

| License | Reference | Notes |
| --- | --- | --- |
| CC0 | https://creativecommons.org/publicdomain/zero/1.0/ | Public-domain dedication; verify the source asset's terms. |
| MIT | https://opensource.org/license/mit | Include the upstream copyright and permission notice where required. |
| Apache-2.0 | https://www.apache.org/licenses/LICENSE-2.0 | Include the upstream license and attribution notices where required. |
| Self-authored | Project records | Original procedural or manually authored project asset. |
| OFL-1.1 | https://openfontlicense.org/ | Noto fonts; retain the upstream OFL.txt with the font. |
| Mixamo (human-approved) | Human approval record | Lean runtime export only; raw Mixamo inputs stay in `incoming/`. |
| Commercial (human-approved) | Human approval record | Lean runtime export only; user retains repository/licensing compliance. |
