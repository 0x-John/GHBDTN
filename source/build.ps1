$ErrorActionPreference = 'Stop'
$sourceRoot = $PSScriptRoot
$appRoot = Split-Path -Parent $sourceRoot
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
    $compiler = Join-Path $framework 'csc.exe'
}
$references = @('System.dll','System.Core.dll','System.Drawing.dll','System.Windows.Forms.dll',
    (Join-Path $framework 'WPF\UIAutomationClient.dll'),
    (Join-Path $framework 'WPF\UIAutomationTypes.dll'),
    (Join-Path $framework 'WPF\WindowsBase.dll'))
$compileArgs = @('/nologo','/target:winexe','/optimize+','/platform:anycpu',
    ('/out:' + (Join-Path $appRoot 'GHBDTN.exe')),
    ('/win32manifest:' + (Join-Path $sourceRoot 'app.manifest')),
    ('/resource:' + (Join-Path $sourceRoot 'en.txt.gz') + ',en.txt.gz'),
    ('/resource:' + (Join-Path $sourceRoot 'ru.txt.gz') + ',ru.txt.gz'))
$compileArgs += '/resource:' + (Join-Path $sourceRoot 'ru-valid.dawg.gz') + ',ru-valid.dawg.gz'
$compileArgs += '/resource:' + (Join-Path $sourceRoot 'ru-tech.lex') + ',ru-tech.lex'
$compileArgs += '/resource:' + (Join-Path $sourceRoot 'en-valid.dawg.gz') + ',en-valid.dawg.gz'
$compileArgs += '/resource:' + (Join-Path $sourceRoot 'en-tech.lex') + ',en-tech.lex'
$compileArgs += '/resource:' + (Join-Path $sourceRoot 'ru-two-edit.idx.gz') + ',ru-two-edit.idx.gz'
foreach ($reference in $references) { $compileArgs += '/reference:' + $reference }
$compileArgs += '/resource:' + (Join-Path $sourceRoot 'app.ico') + ',app.ico'
$compileArgs += '/win32icon:' + (Join-Path $sourceRoot 'app.ico')
$sources = @(
    'App.cs',
    'AssemblyInfo.cs',
    'CaretWord.cs',
    'ChoicePopup.cs',
    'DesktopTheme.cs',
    'EditorSection.cs',
    'Engine.cs',
    'InstanceControl.cs',
    'JoinedWords.cs',
    'Keyboard.cs',
    'LayoutTransition.cs',
    'ListEditor.cs',
    'MainForm.cs',
    'ManualLayoutChange.cs',
    'Native.cs',
    'ObservedInput.cs',
    'Orthography.cs',
    'PersonalLexicon.cs',
    'PhraseHistory.cs',
    'PopupSurface.cs',
    'SessionCorrections.cs',
    'SettingsStore.cs',
    'Spelling.cs',
    'TrayMenu.cs',
    'TwoEditIndex.cs',
    'VisualControls.cs',
    'VocabularyEditor.cs',
    'WindowFrame.cs'
)
foreach ($file in $sources) { $compileArgs += Join-Path $sourceRoot $file }
& $compiler @compileArgs
if ($LASTEXITCODE -ne 0) { throw 'Compilation failed.' }
Write-Host (Join-Path $appRoot 'GHBDTN.exe')
