## Windoctor – Windows Maintenance Tool

As a child, I always wondered how Windows applications were built.
This project is a practical answer to that question.


## Overview

A Windows desktop application developed with C# and Windows Forms, designed to simplify system maintenance, diagnostics, and performance analysis.

This project started from a personal curiosity about how Windows applications are built and evolved into a practical tool for exploring Windows system utilities, event logs, browser data, and maintenance operations.

The main goal is to make Windows maintenance more transparent by presenting diagnostic information in a clear and accessible interface.


## Features

1) Disk Check (CHKDSK)
- List available fixed disk drives.
- Execute CHKDSK with /f and /r parameters.
- Schedule disk checks to run during the next system startup when required.
- Retrieve and display the latest CHKDSK reports from Windows Event Logs.
- Display disk check results directly in the application.


2) System File Checker (SFC)
- Execute sfc /scannow.
- Monitor the execution process.
- Parse the Windows CBS.log file.
- Display information about files repaired during the scan.


3) DISM
- Perform Windows image health scans using DISM /Online /Cleanup-Image /ScanHealth.
- Execute image repairs using DISM /Online /Cleanup-Image /RestoreHealth.
- Parse CBS.log entries to extract diagnostic and repair information.
- Display detected and repaired corruption information.


4) Boot Performance Analysis
- Retrieve Windows boot performance events from the Diagnostics Performance event log.
- Analyze historical boot records.
- Display boot performance information and individual startup phases.
- Compare the selected boot with historical averages.
- Identify applications, drivers, and services associated with slow startup events.
- Present results through charts and detailed reports.


5) Fast Startup Analysis
- Check whether Windows Fast Startup is enabled.
- Retrieve historical startup type information from Windows event logs.
- Identify possible Fast Startup limitations.
- Query available power states using powercfg.


6) System Cleanup
- Analyze temporary files and folders.
- Display folder sizes and the amount of space available for cleanup.
- Select individual cleanup locations.
- Remove temporary files while preserving the original temporary folder structure.
- Analyze the Windows Component Store (WinSxS) using DISM.
- Display component store information, including actual size, shared size, backup data, cache size, and cleanup recommendations.
- Execute the supported DISM component cleanup operation.


7) Browser Cleanup


Supported browsers:

Microsoft Edge, Google Chrome and Mozilla Firefox


Available cleanup categories:
- Browsing cache
- GPU cache
- Code cache
- Browsing history and downloads
- Cookies and website data
- Sessions


Additional functionality:
- Custom browser tree with expandable browser entries.
- Three state selection checkboxes.
- Individual category sizes and selected space totals.
- Vertical scrolling for expanded browser categories.
- Browser process verification before cleanup.
- SQLite database operations for Firefox history and download records.
- Cleanup results showing deleted files, directories, freed space, and deleted database records.

## Screenshot
<p align="center">
  <img src="screenshots/telaInicial.png" width="22%">
  <img src="screenshots/chkdsk.png" width="22%">
  <img src="screenshots/sfc.png" width="22%">
  <img src="screenshots/Dism.png" width="22%">
  <img src="screenshots/analiseBoot.png" width="22%">
  <img src="screenshots/limpezaSistema.png" width="22%">
  <img src="screenshots/limpezaNavegadores.png" width="22%">
</p>

## Demo Video

https://github.com/user-attachments/assets/0b12fa04-5acc-400c-b082-099f33124d16



## Technologies Used

- C#
- Windows Forms (WinForms)
- .NET Framework 4.8
- SQLite – Firefox browsing history and download database operations.
- Microsoft.Diagnostics.Tracing.TraceEvent – Windows diagnostics and tracing support.
- PowerShell – Windows system information and maintenance operations.
- Windows Event Logs – Boot performance and CHKDSK report analysis.
- Windows native utilities – SFC, DISM, CHKDSK, PowerCFG, and wevtutil.
- Visual Studio 2022


## Purpose

This project was created to:

- Explore Windows system maintenance and diagnostic tools.
- Simplify access to information normally scattered across Windows utilities and event logs.
- Provide clear feedback during maintenance operations.
- Develop practical Windows desktop applications using C# and WinForms.
- Study Windows internals, system performance, and browser data management.
- Combine classic Windows inspired interface elements with modern maintenance functionality.


## Development Status

Windoctor is an ongoing personal development project.

New features, improvements, and refinements are continuously added as the application evolves.

The application is provided primarily for educational, experimental, and portfolio purposes. Always review the operation being performed before executing system maintenance or cleanup tasks.


## Author

Developed by Daniel Arantes Telles


## License

This project is licensed under the MIT License - see the LICENSE file for details.


## Notes

Windoctor is an independent project and is not affiliated with or endorsed by Microsoft.
It was developed as part of my technical portfolio and reflects my interest in software development, Windows internals, system diagnostics, and desktop application engineering.
