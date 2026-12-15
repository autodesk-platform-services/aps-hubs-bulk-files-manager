
# APS Hubs Bulk File Manager

![Platforms](https://img.shields.io/badge/Platform-Desktop-lightgray.svg)

![.NET](https://img.shields.io/badge/.NET-8.0-blue.svg)
![Microsoft.AspNetCore](https://img.shields.io/badge/Microsoft.AspNetCore-8.0-green.svg)
![Visual-Studio](https://img.shields.io/badge/Visual%20Studio-2022-green.svg)

[![Node.js](https://img.shields.io/badge/Node.js-20.1-yellow.svg)](https://aps.autodesk.com/)

[![APS-Authentication](https://img.shields.io/badge/APS%20Authentication-v2-blue.svg)](https://aps.autodesk.com/)
[![APS-Data-Management](https://img.shields.io/badge/APS%20Data%20Management-v2-green.svg)](https://aps.autodesk.com/)

![Hangfire](https://img.shields.io/badge/Hangfire-1.8.3-lightgray.svg)
![WebView2 Evergreen](https://img.shields.io/badge/WebView-2.0-lightgray.svg)

![Advanced](https://img.shields.io/badge/Level-Advanced-red.svg)
[![MIT](https://img.shields.io/badge/License-MIT-blue.svg)](http://opensource.org/licenses/MIT)

# Description
This is a desktop sample application for uploading and downloading files between a local machine and folders in Autodesk BIM 360, Autodesk Construction Cloud (ACC), Autodesk BIM 360 Teams, and similar hubs. It demonstrates application-context authentication (2-legged token) and user-context authentication (3-legged token). You can work with single or multiple folders, manage upload/download jobs, and track traffic.

This repository is intended as a **reference sample for developers and power users** who want to see how related **Autodesk Platform Services (APS) APIs** can be used in a real desktop app. It is **not** a formally supported Autodesk product. Maintainers may help with general APS usage questions and issues that affect the sample as published; **specific new features or custom workflows are out of scope** for this repo. If you need additional behavior, **clone or fork the repository** and extend it yourself—the codebase is designed for that. See the [Developer Guide](Documentation/developer-guide.md).

# Thumbnail
<center>
 
 ![](Documentation/Thumnail_bulk.gif)
 
</center>

# Demo
[![https://youtu.be/c9quBMX84NI](http://img.youtube.com/vi/c9quBMX84NI/0.jpg)](https://youtu.be/c9quBMX84NI "APS Hubs Bulk Files Manager")

## Prerequisites
- Knowledge of Data Management API of Autodesk Platform Services (APS)
- Knowledge of .NET Framework and WinForms in C#
- Install Visual Studio (Windows version)
- Install .NET 8 Runtime [installer](https://dotnet.microsoft.com/en-us/download/dotnet/8.0)
- Install [Node.Js](https://nodejs.org/en/download/prebuilt-installer) along with npm
- Install Webview2 Evergreen Runtime
- Create Autodesk APS app to get developer credentials. Visit [Autodesk Platform Sevices Portal](https://aps.autodesk.com), sign up for an account, then [create an app](https://aps.autodesk.com/myapps/create). For this new app, select the type of Web Application as this application will support both 2legged and 3legged authentication. Next input **http://localhost:8083/code** as Callback URL. Finally take note of the **client id** and **client secret**. 
- If you work with BIM360 or ACC, you will also need additional step to connect your APS App to the BIM360 or ACC account. Follow the [tutorial](https://aps.autodesk.com/en/docs/bim360/v1/tutorials/getting-started/get-access-to-account/)

 ## Running Steps
1. Clone this project or download it. It's recommended to install [GitHub desktop](https://desktop.github.com). To clone it via command line, use the following command line on Windows:

    ``git clone https://github.com/autodesk-platform-services/aps-hubs-bulk-files-manager.git``

2. Build a **Release** publish from the solution root (requires Node.js for the React UI on first publish):

    ``dotnet publish Bulk-Uploader-FrontEnd/Bulk-File-Manager.csproj -c Release -r win-x64``

    Output folder: `Bulk-Uploader-FrontEnd\bin\Release\net8.0-windows\win-x64\publish\`

3. Run **`Bulk-File-Manager.exe` from that entire `publish` folder** (do not copy only the `.exe`). The folder must include `ClientApp\dist\` and dependent DLLs. Settings and the local database are stored under `%LocalAppData%\Autodesk\BulkFileManager\`.

4. On first launch, enter your APS **client id** and **client secret** (callback URL in APS portal: `http://localhost:8083/code`), or use **Import Settings** from JSON.

  <img src="Documentation/Readme_img.png" width="600" /> 

4. For detailed functionalities and usages, please check [User Guide](Documentation/user-guide.md).

5. If you are a developer who wants to debug or extend this tool, see the [Developer Guide](Documentation/developer-guide.md).

## Troubleshooting

### HTTP ERROR 500 on `localhost` when the window opens

The UI loads `http://localhost:8083` inside WebView2. A **500** means the embedded web host failed (not APS).

1. **Run from the full publish folder** — confirm `ClientApp\dist\index.html` exists beside the `.exe`.
2. **Only one instance** — close all `Bulk-File-Manager.exe` in Task Manager; a previous run may still hold port **8083**.
3. **Prerequisites** — [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) and [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/).
4. **Reset local data** — exit the app, delete `%LocalAppData%\Autodesk\BulkFileManager\Bulk-Uploader.db` (and `-wal` / `-shm` if present), then restart and re-enter APS credentials.
5. **Logs** — `%LocalAppData%\Autodesk\BulkFileManager\logs\` and `exceptions.txt` in the same folder.

See also GitHub issues [#3](https://github.com/autodesk-platform-services/aps-hubs-bulk-files-manager/issues/3) and [#4](https://github.com/autodesk-platform-services/aps-hubs-bulk-files-manager/issues/4).

## Further Reading
- [Upload Documents to BIM360 or ACC](https://aps.autodesk.com/en/docs/bim360/v1/tutorials/document-management/upload-document-s3/): the workflow how to upload a local file to folder of BIM360 or ACC.
- [Download Documents from BIM360 or ACC](https://aps.autodesk.com/en/docs/bim360/v1/tutorials/document-management/download-document-s3/): the workflow how to download model of BIM360 or ACC to local.
- [APS Tutorial of HubBrowser](https://tutorials.autodesk.io/tutorials/hubs-browser/): tutorial on accessing models of BIM360 or ACC and load them in APS Viewer in the browser.
- [Electron .NET](https://developer.mescius.com/blogs/building-cross-platform-desktop-apps-with-electron-dot-net):  development of desktop applications using web technologies such as the Chromium rendering engine and the Node.js runtime
- [Hangfire](https://www.hangfire.io/): Web monitoring UI which is implemented as an OWIN extension and can be hosted inside any application – ASP.NET, Console or Windows Service.
- [Bogus](https://github.com/bchavez/Bogus): load databases, UI and apps with fake data for testing needs.
- [Fody](https://codingcanvas.com/code-weaving-using-fody/): extensible library for weaving .NET assembly
- [Polly](https://www.pollydocs.org/): .NET resilience library
  

# License
This sample is licensed under the terms of the [MIT License](http://opensource.org/licenses/MIT).
Please see the [LICENSE](LICENSE) file for more details.

# Written by
Based on the Bulk Upload Utility, by Autodesk Consulting:  
  -  Developer/Architect: Daniel Clayson
  -  Developer: Riley Peterson
  -  Architect: Tim Burnham
  -  Architect: Robert Angus
    
Open Source Maintainers
  -  Jayakrishna K [@JKAdskHub](https://github.com/JKAdskHub)
