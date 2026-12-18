<p align="right"><a href="README.md">English</a></p>

# NeuroAnnotator（繁體中文）

NeuroAnnotator 是一套完全離線的 Windows 桌面圖片資料集人工標記工具。它讓同一圖片池可建立並獨立管理多份分類（CLA）、物件偵測（OBD）與分割（SEG）標註集。

> 第一版刻意不包含模型訓練、推論、自動標記、雲端儲存、帳號、遙測或自動更新。

## 功能

- 以可見進度匯入 PNG、JPG、JPEG、BMP 圖片檔案或資料夾；PNG／JPG／JPEG 保留原格式，BMP 轉換為 PNG。
- 瀏覽、搜尋、排序、預覽、刪除選取或全部圖片，並處理遺失的專案圖片。
- 使用 Ctrl 選取個別圖片，或使用 Shift 依目前可見順序選取範圍。選取張數決定批次刪除、選取圖片 ZIP 及選取 ROI 匯出的範圍。
- 可調整圖片清單欄寬，也可拖曳工作區分隔線調整面板寬度。各頁欄寬在本次執行期間保留。清單放不下所有欄位時，可用水平捲軸查看。「圖片」、「標註」與「完成與匯出」的清單也支援按住 Shift 滾動滑鼠滾輪來水平捲動。單擊或雙擊清單空白處會保留選取項目。
- 「圖片」、「標註」與「完成與匯出」共用清單的欄寬下限會隨 DPI 縮放，拖曳時不會縮到下限以下，最右欄也會即時補滿剩餘空間。四個工作流程頁籤皆提供懸停回饋，並保留目前頁面的辨識狀態。
- 從同一個對話框建立多份彼此隔離的 CLA、OBD、SEG 標註集，並可在標註頁或資料集頁直接切換標註集。
- 在圖片清單查看每張圖片現有的標記類別與標註數量，並可依兩者排序。
- 支援 CLA 類別指定、OBD 矩形，以及 SEG 矩形、橢圓、多邊形、筆刷、線形與局部橡皮擦。繪製手勢必須從圖片內開始，超出時會限制在圖片邊界。畫筆標註完成或取消前，畫布縮圖會持續隱藏。SEG 筆刷閉環時會補上未覆蓋的像素，並保留原有同類別標註。
- SEG 畫筆（P）區域完成前，每次放開的畫筆落筆都可獨立 Undo，且此階段不提供 Redo；區域閉合後，整個標註視為一個 Undo／Redo 動作。筆刷（B）每次放開仍直接完成一個標註。CLA 單張或批次指定、取代、清除均不加入 Undo／Redo。
- 可將 CLA 類別套用至圖片清單的所有選取圖片；批次處理會在單張失敗後繼續，並回報失敗圖片與原因。
- 圖片、資料夾與 JSON 匯入，以及三種匯出工作，共用同一個專案工作佇列，依加入順序執行。佇列顯示進度、執行中動畫，以及可展開的警告與錯誤詳情。關閉主視窗時會先詢問，若仍有活動工作，再確認是否取消工作。
- SEG 橡皮擦工具按住 Ctrl 時顯示減號提示；OBD 矩形標註不顯示該提示。
- 每個被選取的 OBD 或 SEG 區塊都會顯示外接矩形與八個縮放控制點。
- 新類別會取得不重複的隨機 RGB 顏色；儲存及匯出的顏色統一使用 `rgba(R, G, B, 1)`，使用者自訂色彩會加上 `-custom`。
- 使用同步的數值欄位與滑桿調整筆寬及標註不透明度。標註與橡皮擦預覽皆使用類別顏色及固定 40% 不透明度。
- 不透明度的 `%` 顯示於輸入框線外。標註顯示與輔助線控制項旁有固定文字；輔助線提示會依目前狀態說明按下後的動作。
- 切換像素尺寸相同的圖片時保留縮放與畫布位置。CLA 類別名稱在顯示標註時固定於畫布左上角。使用 OBD 或 SEG 繪製及擦除工具時，可切換水平與垂直輔助線的顯示。
- 將圖片設為 `train`、`test`、未分配或 `not_used`；支援分層自動切分及 Retest 管理。
- 透過 JSON 預檢視窗匯入至選取的標註集，可預覽 CLASS 類別與 SET 值、驗證標註集類型，並要求明確同意未知欄位。圖片依完全相同且區分大小寫的顯示檔名比對。所有類型的 CLASS 都支援添加到空白與覆蓋，OBD／SEG 另支援追加。SET 支援添加到空白與覆蓋，其中空白指未分配且 Retest 關閉。尺寸不符會略過整張圖片，無效 SET 會保留既有狀態與 Retest，無效標註則只略過該筆。其餘有效資料以單一交易匯入，警告會顯示在完成的工作卡片上。JSON 匯入不改變 Undo／Redo 歷史。
- 可將目前的標註集匯出為 JSON，或將選取圖片或所有可用圖片以原尺寸匯出成不分資料夾的 ZIP。OBD／SEG 另可匯出分類 ROI ZIP，每個物件或區域以原圖解析度裁切一張 PNG，依類別存入資料夾。裁切保留標註外接矩形內的所有原圖像素，包含 SEG 輪廓外的部分。匯出時會略過缺失圖片。如果只有部分裁切失敗，工作會保留成功的裁切圖並回報失敗原因。不安全或衝突的資料夾名稱也會自動調整，並在同一份工作詳情中回報。
- 保存本機資料庫備份與每日診斷日誌；在檔案替換失敗時可安全還原專案。
- 可從可攜式 x64 ZIP 完全離線執行，啟動時主視窗預設最大化。可選擇三種外觀風格，也可從「說明」選單查閱快捷鍵。

## 系統需求

- Windows 10 或 Windows 11 x64
- .NET Framework 4.7.2 Runtime
- 專案必須位於本機固定磁碟；程式會刻意拒絕網路、可移除、NAS 與雲端同步位置

## 快速上手

1. 將可攜式 ZIP 完整解壓縮至資料夾，執行 `NeuroAnnotator.exe`，並保留執行檔旁的相依程式庫。首次啟動時選擇外觀風格，日後可用外觀設定按鈕更換。確認套用的風格會儲存到目前的 Windows 使用者設定。
2. 從「專案」選單建立或開啟 `.na` 專案。在「圖片」頁匯入檔案或資料夾，再到工作佇列查看進度。舊 `.neurocle` 專案請參考下方轉換說明。
3. 在「標註」頁建立或選取 CLA、OBD 或 SEG 標註集，再選擇圖片與類別開始標註。在「資料集分配」頁分配資料集並管理「再測試」（Retest）旗標。
4. 在「完成與匯出」頁選擇標註 JSON、完整圖片 ZIP，或 OBD／SEG 標註集的分類 ROI ZIP。ZIP 可匯出選取圖片或全部可用圖片。匯出全部時也會包含被目前搜尋條件隱藏的圖片。輸出位置與警告可在工作佇列查看。

## 專案檔案與設定

新建專案及另存新檔預設使用 `.na`。開啟舊 `.neurocle` 專案時，程式會先詢問，確認後才在原目錄將資料庫改為相同基本檔名的 `.na`。取消會保留原檔並結束這次開啟操作；已有同名 `.na` 檔時不會覆寫。

搬移或備份專案時，請一併保留專案資料庫及對應的 `<專案名>.images`、`<專案名>.backups` 資料夾。轉換會沿用這些資料夾。備份清單可讀取 `.na` 與 `.neurocle` 資料庫備份；`.na` 專案的新備份使用 `.na`。資料庫備份不包含受管理圖片檔案。

外觀偏好儲存於 `%LOCALAPPDATA%\NeuroAnnotator\appearance.txt`。若新設定檔不存在，程式會讀取舊 `%LOCALAPPDATA%\Neurocle\appearance.txt` 偏好；確認變更後會儲存至新位置。

切換至不同專案時會清除前一專案的圖片搜尋。同一專案內的背景匯入及備份還原會保留搜尋，因此新匯入圖片可能被搜尋條件隱藏。可清除搜尋，或使用已完成匯入卡片的查看功能，找到該批仍存在的圖片。

## 建置與測試

從原始碼建置時，請安裝 Visual Studio 2022 的「.NET 桌面開發」工作負載與 .NET Framework 4.7.2 目標套件。若複製儲存庫時未取得 Git LFS 素材，請執行 `git lfs pull` 下載儲存庫的範例圖片。可在 Visual Studio 開啟 `Neurocle.sln`，或在儲存庫根目錄使用 Visual Studio 的開發人員 PowerShell 執行：

```powershell
$vsWhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
$vstest = & $vsWhere -latest -products * -find 'Common7\IDE\CommonExtensions\Microsoft\TestWindow\vstest.console.exe' | Select-Object -First 1
if (-not $vstest) { throw 'VSTest console was not found.' }
msbuild Neurocle.sln -restore -m -p:Configuration=Release -p:Platform=x64
if ($LASTEXITCODE -ne 0) { throw 'Release x64 build failed.' }
& $vstest 'tests\Neurocle.Tests\bin\x64\Release\Neurocle.Tests.dll' /Platform:x64 '/TestCaseFilter:TestCategory!=ManualPerformance'
```

GitHub Actions 會在 `windows-2022` 建置 Release x64、執行非手動 MSTest 測試，並封裝與驗證可攜式執行內容。若要一併執行手動效能測試，可省略測試篩選條件。

## 可攜式發佈

應用程式輸出位於 `src\Neurocle.WinForms\bin\x64\Release`。以下命令可建立可攜式壓縮檔：

```powershell
New-Item -ItemType Directory -Force -Path artifacts | Out-Null
Compress-Archive -Path .\src\Neurocle.WinForms\bin\x64\Release\* -DestinationPath .\artifacts\NeuroAnnotator-win-x64.zip -Force
```

解壓縮後直接執行 `NeuroAnnotator.exe`。ZIP 會包含 x64 SQLite 原生程式庫與 `THIRD-PARTY-NOTICES.md`。

目前 GitHub Actions 的下載產物仍命名為 `Neurocle-win-x64`，內含 `Neurocle-win-x64.zip`，實際啟動檔為 `NeuroAnnotator.exe`。上方命令則使用新產品名稱建立本機壓縮檔。

## 匿名驗收素材

Release 驗收時請不要使用私人資料集。可改用下列命令建立三張小型合成 PNG：

```powershell
& .\tools\New-AcceptanceAssets.ps1 -OutputDirectory .\artifacts\acceptance\images
```

完整且可重跑的檢查表請參考[Release Candidate 驗收文件](docs/acceptance/release-candidate.md)。

## 文件

- [領域脈絡](CONTEXT.md)
- [正式產品規格](docs/specs/ai-labeling-tool.md)
- [標註工作流程與圖片匯入更新規格](docs/specs/annotation-workflow-import-update.md)
- [標註工作區改善與分類 ROI 匯出規格](https://github.com/scliu0526/NeuroAnnotator/issues/186)
- [NeuroAnnotator 更名與工作區修正規格](docs/specs/neuroannotator-workspace-fixes.md)
- [NeuroAnnotator 更名與工作區修正實作計畫](docs/plans/neuroannotator-workspace-fixes.md)
- [實作計畫](docs/plans/implementation-plan.md)
- [測試與驗收計畫](docs/plans/test-and-acceptance-plan.md)
- [架構決策紀錄](docs/adr/)
- [第三方授權聲明](licenses/THIRD-PARTY-NOTICES.md)

## 授權聲明

第三方執行期授權資訊請見 [licenses/THIRD-PARTY-NOTICES.md](licenses/THIRD-PARTY-NOTICES.md)，且會隨可攜式發佈包一併提供。
