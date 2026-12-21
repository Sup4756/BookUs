# Học cùng AI bằng PDF trên Windows

BookUs mở NodeTrail như một dịch vụ học độc lập từ menu **Học cùng AI**. Người học tải PDF họ có quyền sử dụng trực tiếp vào NodeTrail. Giao diện gốc đọc PDF, tạo sơ đồ kiến thức và câu hỏi, chấm đáp án rồi gợi ý ôn lại phần chưa vững. NodeTrail dùng phiên người học riêng. BookUs dùng tài khoản cửa hàng và SQL Server hiện có.

## Chạy NodeTrail

Cài Docker Desktop, Python 3.12, uv, Node.js và pnpm. Chạy từ thư mục gốc BookUs. Thư mục đích phải chưa tồn tại.

```powershell
$nodeTrail = Join-Path (Get-Location) 'artifacts/nodetrail-runtime'
py -3.12 integrations/nodetrail/prepare_runtime.py 'integrations/nodetrail/NodeTrail-source.zip' $nodeTrail
Set-Location $nodeTrail
docker compose up -d --wait db tei
Push-Location apps/api
uv sync --locked
Pop-Location
Push-Location apps/web
pnpm install --frozen-lockfile
Pop-Location
```

Dùng một database PostgreSQL riêng cho NodeTrail. Nếu cần tạo mới, chạy `docker compose exec db createdb -U postgres bookus_nodetrail`. PostgreSQL mặc định dùng cổng 54322 và TEI dùng cổng 8080.

Sao chép [mẫu biến môi trường](../integrations/nodetrail/.env.example) vào `.env` tại thư mục runtime. Điền `DATABASE_URL`, một `API_KEY` ngẫu nhiên cho web NodeTrail gọi API, `DEEPSEEK_API_KEY`, các mô hình DeepSeek, và khóa cùng mô hình Gemini để kiểm chứng. Giữ khóa thật trong file cục bộ. Chế độ nghiên cứu sâu qua web có thể cần `SEARCH_PROVIDER` và `SEARCH_API_KEY` nếu PDF thiếu thông tin. Dùng PDF có lớp văn bản và dưới 20 MB. Tùy chọn `--local-uploads` lưu PDF vào thư mục riêng của runtime và bật luồng tải có xác nhận đồng ý.

```powershell
Push-Location apps/api
./.venv/Scripts/python.exe -m app.migrate
Pop-Location
./apps/api/.venv/Scripts/python.exe scripts/run_live.py --service check
```

Mở ba terminal tại thư mục runtime và chạy mỗi lệnh ở một terminal.

```powershell
./apps/api/.venv/Scripts/python.exe scripts/run_live.py --service api --local-uploads
./apps/api/.venv/Scripts/python.exe scripts/run_live.py --service worker --local-uploads
./apps/api/.venv/Scripts/python.exe scripts/run_live.py --service web
```

Trang NodeTrail nằm ở `http://127.0.0.1:3000/`, API nội bộ ở `http://127.0.0.1:8000/`. Khóa AI và khóa API được giữ ở phía máy chủ NodeTrail.

## Mở từ BookUs

Đặt `NodeTrail__WebUrl=http://127.0.0.1:3000/` trong môi trường BookUs hoặc dùng mục tương ứng trong [mẫu cấu hình BookUs](../appsettings.Local.example.json). Khởi động BookUs bằng `dotnet run --project BookUs.csproj --launch-profile https`.

Đăng nhập BookUs, chọn **Học cùng AI → Mở dịch vụ học NodeTrail**. Trong NodeTrail, tạo chủ đề, chọn PDF, xác nhận điều khoản xử lý rồi bắt đầu. Khi sơ đồ sẵn sàng, xác nhận sơ đồ để bắt đầu trắc nghiệm. NodeTrail dùng hồ sơ học để chỉ ra phần cần ôn. Khi triển khai cho nhiều khách hàng, dùng URL HTTPS của NodeTrail và áp dụng kiểm soát truy cập cho dịch vụ đó.
