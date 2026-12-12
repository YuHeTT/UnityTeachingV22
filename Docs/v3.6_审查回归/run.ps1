# 用 Windows 自带 csc 做无界面回归（不启动 Unity）
$csc="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /out:offline.exe Stub.cs ..\..\Assets\Irrigation\Scripts\ManagementScore.cs ..\..\Assets\Irrigation\Scripts\ForecastSimulator.cs OfflineCheck.cs
& .\offline.exe