# MDD4All.MCP4EA.Server

MCP server for Sparx Systems Enterprise Architect (EA). It lets an MCP client such as Claude Code read and
change EA models.

## Usage

The package is meant to be used through the Claude Code plugin `ea-modeling`, which starts and configures it:

```
claude plugin marketplace add specificator/mcp4ea-marketplace
claude plugin install ea-modeling@specificator
```

## Requirements

- Windows with Enterprise Architect. Tested with EA 14.1 and 17.1 (32-bit), other versions are not tested.
- EA model files in `.eap` or `.eapx` format. `.qea` files are not listed by the server.
- .NET 10 SDK (for `dnx`)

## What happens on your computer

The package contains the EaServer, the process which talks to EA. The server copies it to
`%LOCALAPPDATA%\MCP4EA` and registers a Windows scheduled task for your user which starts it. The EaServer
only listens on `localhost` and requires an access token.

## Data

Model content which the tools read is passed to the MCP client and from there to the AI model it uses. Check
that you are allowed to share the content of your models with that provider.

## Trademarks

This is an independent project. It is not affiliated with or endorsed by Sparx Systems. Enterprise Architect
is a product of Sparx Systems Pty Ltd.
