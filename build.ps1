$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
function EncodeFile($p){[Convert]::ToBase64String([IO.File]::ReadAllBytes((Resolve-Path $p).Path))}
New-Item -ItemType Directory -Force dist | Out-Null
$page=Get-Content src/index.html -Raw -Encoding UTF8
$page=$page.Replace('__DEMO__',(EncodeFile example/sample.pdf)).Replace('__BUNDLE__',(EncodeFile vendor/pdf.min.mjs)).Replace('__WORKER__',(EncodeFile vendor/pdf.worker.min.mjs)).Replace('__NOTICE__',(Get-Content vendor/PDFJS-LICENSE.txt -Raw -Encoding UTF8))
[IO.File]::WriteAllText((Join-Path $PWD 'dist\AuthorDesk.html'),$page,[Text.UTF8Encoding]::new($false))
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /optimize+ /nowarn:0649 /target:winexe /out:dist\AuthorDesk.exe /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /resource:dist\AuthorDesk.html,page src\Desk.cs
if($LASTEXITCODE){throw 'Build failed'}
Compress-Archive -Path dist\AuthorDesk.exe,dist\AuthorDesk.html,README.md,vendor\PDFJS-LICENSE.txt -DestinationPath dist\AuthorDesk-Windows-0.4.0.zip -Force
