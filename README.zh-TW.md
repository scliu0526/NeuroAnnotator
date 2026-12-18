<p align="right"><a href="README.md">English</a></p>

# NeuroAnnotator（繁體中文）

NeuroAnnotator 是一套完全離線的 Windows 桌面圖片資料集人工標記工具。它讓同一圖片池可建立並獨立管理多份分類（CLA）、物件偵測（OBD）與分割（SEG）標註集。

> 第一版刻意不包含模型訓練、推論、自動標記、雲端儲存、帳號、遙測或自動更新。

## 功能

- 以可見進度匯入 PNG、JPG、JPEG、BMP 圖片檔案或資料夾；PNG／JPG／JPEG 保留原格式，BMP 轉換為 PNG。
- 瀏覽、搜尋、排序、預覽、刪除選取或全部圖片，並處理遺失的專案圖片。
- 在圖片清單按住 Shift 並滾動滑鼠滾輪可水平捲動，不會改變選取項目。
- 從同一個對話框建立多份彼此隔離的 CLA、OBD、SEG 標註集，並可在標註頁或資料集頁直接切換標註集。
- 在圖片清單查看每張圖片現有的標記類別與標註數量，並可依兩者排序。
- 支援 CLA 類別指定、OBD 矩形，以及 SEG 矩形、橢圓、多邊形、筆刷、線型與局部橡皮擦；繪製手勢必須從圖片內開始，開始後可移出圖片並沿邊界限制；畫筆標註完成或取消前，畫布縮圖會持續隱藏。SEG 筆刷閉環時只補上同類別區域中的空白像素，不會清除原有標註。
- SEG 畫筆（P）區域完成前，每次放開的畫筆落筆都可獨立 Undo，且此階段不提供 Redo；區域閉合後，整個標註視為一個 Undo／Redo 動作。筆刷（B）每次放開仍直接完成一個標註。CLA 單張或批次指定、取代、清除均不加入 Undo／Redo。
- 可將 CLA 類別套用至圖片清單的所有選取圖片；批次處理會在單張失敗後繼續，並回報失敗圖片與原因。
- 展開匯入工作卡片時，詳細資訊顯示於操作按鈕下方並增加卡片高度，不會遮住其他控制項。
- SEG 橡皮擦工具按住 Ctrl 時顯示減號提示；OBD 矩形標註不顯示該提示。
- 每個被選取的 OBD 或 SEG 區塊都會顯示外接矩形與八個縮放控制點。
- 新類別會取得不重複的隨機 RGB 顏色；儲存及匯出的顏色統一使用 `rgba(R, G, B, 1)`，使用者自訂色彩會加上 `-custom`。
- 使用同步的數值欄位與滑條調整筆寬和透明度；標註與橡皮擦預覽皆使用標籤顏色及固定 40% 透明度。
- 將圖片設為 `train`、`test`、未分配或 `not_used`；支援分層自動切分及 Retest 管理。
- 透過單一 JSON 預檢視窗匯入選取的標註集，可預覽 CLASS 類別與 SET 值、行內驗證標註集類型，並要求明確同意未知欄位。圖片只以區分大小寫的完全相同顯示檔名匹配。CLASS 模式為 CLA 添加到空白或覆蓋、OBD／SEG 添加到空白／追加／覆蓋；所有類型的 SET 僅有添加到空白或覆蓋，且空白須同時為未分配、Retest 關閉。尺寸不符會略過整張圖片；無效 SET 保留既有狀態與 Retest；個別無效標註只略過該筆。其餘有效資料以單一交易匯入，完成但有警告時可在工作卡片追查原因。JSON 匯入不改變 Undo／Redo 歷史。
- 匯出一份選取的標註集 JSON；選取圖片或所有可用圖片可獨立輸出為扁平 ZIP。
- 保存本機資料庫備份與每日診斷日誌；在檔案替換失敗時可安全還原專案。
- 可從可攜式 x64 ZIP 完全離線執行，啟動時主視窗預設最大化。

## 系統需求

- Windows 10 或 Windows 11 x64
- .NET Framework 4.7.2 Runtime
- 專案必須位於本機固定磁碟；程式會刻意拒絕網路、可移除、NAS 與雲端同步位置

## 建置與測試

可使用安裝 .NET Framework 4.7.2 支援的 Visual Studio 2019 以上版本開啟 `Neurocle.sln`，或在 PowerShell 執行：

```powershell
& 'C:\Program Files (x86)\Microsoft Visual Studio\2019\Community\MSBuild\Current\Bin\amd64\MSBuild.exe' Neurocle.sln -m:1 -p:Configuration=Release -p:Platform=x64
& 'C:\Program Files (x86)\Microsoft Visual Studio\2019\Community\Common7\IDE\CommonExtensions\Microsoft\TestWindow\vstest.console.exe' 'tests\Neurocle.Tests\bin\x64\Release\Neurocle.Tests.dll'
```

目前自動化測試共有 291 個 MSTest。GitHub Actions 會在 `windows-2022` 執行建置、測試、封裝與可攜式執行內容檢查。

## 可攜式發佈

應用程式輸出位於 `src\Neurocle.WinForms\bin\x64\Release`。以下命令可建立可攜式壓縮檔：

```powershell
New-Item -ItemType Directory -Force -Path artifacts | Out-Null
Compress-Archive -Path .\src\Neurocle.WinForms\bin\x64\Release\* -DestinationPath .\artifacts\NeuroAnnotator-win-x64.zip -Force
```

解壓縮後直接執行 `NeuroAnnotator.exe`。ZIP 會包含 x64 SQLite 原生程式庫與 `THIRD-PARTY-NOTICES.md`。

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
- [實作計畫](docs/plans/implementation-plan.md)
- [測試與驗收計畫](docs/plans/test-and-acceptance-plan.md)
- [架構決策紀錄](docs/adr/)
- [第三方授權聲明](licenses/THIRD-PARTY-NOTICES.md)

## 授權聲明

第三方執行期授權資訊請見 [licenses/THIRD-PARTY-NOTICES.md](licenses/THIRD-PARTY-NOTICES.md)，且會隨可攜式發佈包一併提供。
