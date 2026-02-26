SHELL := /bin/sh

EXT_DIR := extension
APP_DIR := sample-app/SampleWpfApp
SOLUTION := WpfLiveInspector.sln
CONFIG ?= Debug

NPM ?= npm
DOTNET ?= dotnet
CODE ?= code

.PHONY: help ext-install ext-build ext-watch ext-open app-build app-run app-clean dotnet-build dotnet-clean clean package-vsix doctor

help:
	@echo "Targets:"
	@echo "  make doctor       - show required tools"
	@echo "  make ext-install  - npm install in the VS Code extension"
	@echo "  make ext-build    - compile the VS Code extension"
	@echo "  make ext-watch    - watch/compile the VS Code extension"
	@echo "  make ext-open     - open the extension folder in VS Code"
	@echo "  make app-build    - build the sample WPF app"
	@echo "  make app-run      - run the sample WPF app (Debug by default)"
	@echo "  make dotnet-build - build the whole .sln"
	@echo "  make clean        - clean extension output and .NET build output"
	@echo "  make package-vsix - package the extension into a VSIX (requires npx @vscode/vsce)"
	@echo ""
	@echo "Examples:"
	@echo "  make ext-install ext-build"
	@echo "  make app-run"
	@echo "  make package-vsix"

# ---- Extension ----
ext-install:
	cd $(EXT_DIR) && $(NPM) install

ext-build:
	cd $(EXT_DIR) && $(NPM) run compile

ext-watch:
	cd $(EXT_DIR) && $(NPM) run watch

ext-open:
	$(CODE) $(EXT_DIR)

package-vsix:
	cd $(EXT_DIR) && npx @vscode/vsce package

# ---- WPF / .NET ----
app-build:
	cd $(APP_DIR) && $(DOTNET) build -c $(CONFIG)

app-run:
	cd $(APP_DIR) && $(DOTNET) run -c $(CONFIG)

dotnet-build:
	$(DOTNET) build $(SOLUTION) -c $(CONFIG)

app-clean:
	cd $(APP_DIR) && $(DOTNET) clean -c $(CONFIG)

dotnet-clean:
	$(DOTNET) clean $(SOLUTION) -c $(CONFIG)

# ---- Misc ----
clean:
	- cd $(EXT_DIR) && $(NPM) run clean
	- $(DOTNET) clean $(SOLUTION) -c $(CONFIG)

doctor:
	@echo "Checking common tools..."
	@printf "dotnet: "; command -v $(DOTNET) >/dev/null 2>&1 && $(DOTNET) --version || echo "missing"
	@printf "node:   "; command -v node >/dev/null 2>&1 && node --version || echo "missing"
	@printf "npm:    "; command -v $(NPM) >/dev/null 2>&1 && $(NPM) --version || echo "missing"
	@printf "code:   "; command -v $(CODE) >/dev/null 2>&1 && $(CODE) --version | head -n 1 || echo "missing"
	@echo ""
	@echo "On Windows, run WPF targets from PowerShell, Git Bash, or another shell with GNU make installed."
