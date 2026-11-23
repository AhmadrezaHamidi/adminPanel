All pentest and QA test scripts (Windows PowerShell 5.1 or PowerShell 7).

1. Unzip, keep the folder layout.
2. Open PowerShell in this folder.
3. Run all:   powershell -ExecutionPolicy Bypass -File .\Run-AllTests.ps1 -CaptchaBypass <Captcha:DevBypass value>
   One test:  powershell -ExecutionPolicy Bypass -File .\pentest-fixes\Test-CookieFlags.ps1 -CaptchaBypass <value>

Defaults: Admin / Admin@123, Identity http://localhost:5005, Facility http://localhost:55454.
Test user pentestqa1 / PtUser#2026a is created automatically. Admin password is never changed.
If Windows blocks the files: Get-ChildItem -Recurse | Unblock-File
