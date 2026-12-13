# Nivora browser extension

## Build

```powershell
cd src/extension/nivora-phone-advisor-extension
npm install
npm run build
```

Copy `manifest.json` and `popup.html` into the same `dist` folder before loading unpacked:

```powershell
Copy-Item manifest.json, popup.html dist\
```

Chrome or Edge:

1. Open `chrome://extensions` or `edge://extensions`.
2. Enable Developer mode.
3. Click **Load unpacked**.
4. Select `src/extension/nivora-phone-advisor-extension/dist`.

The API must run at `http://localhost:5080`, and the website must run at `http://localhost:5173`.

## Permissions

The extension uses `activeTab` and `scripting`. It does not request browsing-history or cookie access and does not collect credentials or payment details.
