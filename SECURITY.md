# Security Policy

## Supported versions

Security fixes go into the latest release only. Please update to the latest version of
[nNIS on NuGet](https://www.nuget.org/packages/nNIS) before reporting an issue.

## Reporting a vulnerability

Please do not open a public issue for a security problem. Report it privately through
[GitHub private vulnerability reporting](https://github.com/spallaro/nNIS/security/advisories/new) instead.

Please include the affected version, what an attacker can do, and the steps or data (for example the APDU
responses of a crafted card) that show it. Please leave out the NIS of a real card: replace its digits, also in the
APDU log. You will get an answer within a few days.

nNIS reads data that comes from the outside: the card, through the reader. A security problem is, for example, a card
that makes the library send commands without end, take memory or time out of proportion to the 12 bytes it reads, or
fail with something other than the exceptions the documentation names. Content that is not 12 ASCII digits returned
as a valid NIS is one too.

The NIS is readable by anyone near the card, without the PIN, and nNIS does not check that the card is genuine: a
crafted card can answer with any NIS, as the README says. A NIS alone must not be used to authenticate a person. That
is how the card and the library work, not a vulnerability.

## Published advisories

The [security advisories](https://github.com/spallaro/nNIS/security/advisories) list the vulnerabilities fixed so
far, with the affected and the fixed versions.
