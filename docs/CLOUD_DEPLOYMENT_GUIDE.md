# Triển khai và vận hành BookUs trên AWS

Bộ file triển khai đã được chuẩn bị thực tế; hướng dẫn được tạo trước và cập nhật trong quá trình làm. Không tạo tài nguyên AWS hoặc thay đổi database local trong lượt này.

## Trạng thái và việc cần làm tiếp

- Phương án: một EC2 Ubuntu x86_64 chạy Docker Compose gồm Caddy, Frontend Razor, Backend API và SQL Server. Registry: GitHub Container Registry (GHCR).
- Database chính phải được chuyển từ **BookUs_Demo** (catalog57 sách đã duyệt), không dùng database VNPAY Sandbox hai sách.
- AWS chưa được tạo/cấu hình. Không có deployment thật đã được xác nhận.
- Workflow sẽ build/test/image trên `master`; chỉ deploy sau khi repository variable `DEPLOY_ENABLED=true` và cấu hình GitHub Environment `production` đầy đủ. Có nút chạy thủ công.
- Trước khi vận hành: đọc toàn bộ hướng dẫn; chuẩn bị domain/subdomain, EC2 và bí mật riêng. Không commit `.env`, private key, backup SQL hoặc `appsettings.Local.json`.
- Kiểm chứng local: hai Docker image Linux đã build/run, health200 và version đúng, non-root, key directory0700, không chứa `appsettings.Local.json`; Compose/Caddy/shell hợp lệ; **9/9 deployment checks** đạt. Đây chưa phải bằng chứng full stack SQL/HTTPS/domain trên AWS đã chạy.
- CI thực tế xem tại [GitHub Actions của BookUs](https://github.com/Sup4756/BookUs/actions/workflows/cloud.yml), chọn đúng SHA. `DEPLOY_ENABLED` đã được kiểm tra là chưa đặt, nên CD không gọi AWS trong lượt bàn giao.

## Nếu phải tiếp tục khi không còn Codex

Theo thứ tự: hoàn tất file Docker/Compose → cấu hình EC2 và DNS → chuyển backup BookUs_Demo và ảnh qua SSH → restore SQL Server → cấu hình môi trường → deploy thủ công lần đầu → cấu hình GitHub Environment/Secrets → bật CD → kiểm tra health và phiên bản. Những lệnh và bước cụ thể bên dưới được cập nhật trong quá trình thực hiện.

## Lịch sử Git đã xác nhận

Ở lần checkpoint trước, các lệnh commit/push thực tế có trong lịch sử phiên:

```powershell
git commit -m "Checkpoint Main VNPAY environment and acceptance fixes"
git push origin HEAD:refs/heads/master
git rev-parse HEAD
git status --short --branch
git rev-list --left-right --count HEAD...origin/master
```

Kết quả: `7b8402c6566cf6c7cb72f281247cba539903cfc8`, push `origin/master` thành công, working tree sạch lúc đó. Stage lúc đó dùng `git add --` với danh sách35 đường dẫn đã duyệt, **không dùng `git add .`**. Lệnh của lượt triển khai cloud sẽ được bổ sung sau khi thực hiện, không suy đoán.

## 1. Kiến trúc và giới hạn cần biết

```text
Internet HTTPS → Caddy :443 → Frontend :8080
Frontend → https://API_DOMAIN → Caddy (DNS trong Docker network) → Backend :8080 → SQL Server :1433
VNPAY → HTTPS API_DOMAIN/api/payments/vnpay/ipn → Backend → BookUs_Demo
Git push master → CI → GHCR images:<commit SHA> → [DEPLOY_ENABLED=true] OIDC/SSM → EC2 Compose
```

- Chỉ Caddy publish80/443 ra EC2. Không mở1433,8080,7286,7486 ra Internet.
- API domain bên ngoài chỉ cho GET IPN đúng đường dẫn, GET/HEAD ảnh, `/health`, `/version`; các REST endpoint khác chỉ nhận từ IP Frontend trong Docker. Không tin X-Forwarded-* do Internet tự gửi.
- Frontend gọi API bằng HTTPS qua alias Docker của Caddy, vẫn xác minh certificate. Caddy→app là HTTP trên bridge riêng của cùng EC2; app chỉ tin forwarded headers từ Caddy172.30.0.10. Không tắt JWT/HTTPS guard hoặc dùng `curl -k`.
- SQL Server2025 được chọn vì nguồn LocalDB thực tế là **17.0.4025.3**. Không restore backup17.x vào SQL Server2022/16.x. `MSSQL_PID=Developer` chỉ cho học tập/demo, không phải giấy phép sản phẩm thương mại.
- Một Frontend, một Backend. Session/guest-cart credential/mapping return hiện ở memory Frontend: redeploy Frontend yêu cầu đăng nhập lại và có thể mất giỏ guest chưa gắn tài khoản. Hồ sơ, địa chỉ, giỏ đã gắn tài khoản, đơn/giao dịch trong DB không bị xóa. Nếu đang thanh toán khi redeploy, đăng nhập lại rồi xem Đơn hàng; IPN vẫn là nguồn xác nhận Paid. Tránh deploy giữa buổi demo/thanh toán.
- Volume backend_keys bảo toàn checkout ticket/reviewToken; frontend_keys bảo toàn khóa antiforgery/TempData. Không xóa hai volume này khi restart. Chưa có session phân tán; không scale nhiều Frontend instance trong cấu hình này.
- Ảnh/SQL/keys/chứng chỉ ở named volumes ổn định, ngoài image. Đừng dùng `docker compose down -v`, `docker volume prune` hay `docker system prune --volumes`.
- AI/NodeTrail không nằm trong Compose hay workflow này. Giữ nguyên gói/source/launcher hiện có. Khi teammate có runtime Linux đã kiểm chứng, triển khai độc lập rồi đặt `NODETRAIL_WEB_URL=https://...`; cần PostgreSQL, Python3.12/uv, Node/pnpm, inference/API keys và storage riêng theo `docs/NODETRAIL.md`. Không đặt localhost/đường dẫn Windows làm URL cloud; không có dịch vụ AI hợp lệ thì để trống, không tuyên bố AI đã deploy.

## 2. Chuẩn bị AWS, ngân sách và domain

**Ở trình duyệt/AWS Console:**

1. Đăng ký AWS, bật MFA cho root; dùng tài khoản/role quản trị của bạn cho thao tác Console. Không tạo AWS access key cho workflow này.
2. Chọn Region **Asia Pacific (Singapore), ap-southeast-1**, dùng nhất quán các bước sau.
3. Mở **Billing and Cost Management → Budgets → Create budget → Monthly cost budget**. Đặt tên `BookUs-demo`, ví dụ20USD, email của bạn; thêm cảnh báo Actual50/80/100% và Forecast100%. Xác nhận email nếu được yêu cầu. **Budget là cảnh báo, không tự chặn hóa đơn.**
4. Mở AWS Pricing Calculator, tính **EC2 Linux t3.large On-Demand**, số giờ thực tế, EBS gp350GiB, public IPv4 và data transfer. Không giả định Free Tier/credit bao hết. Instance, disk, IPv4 và snapshot có thể tính phí riêng. Không tạo ALB, NAT Gateway, RDS, Kubernetes cho phương án này.
5. Chuẩn bị domain thuộc quyền bạn. Dùng `books.YOUR_DOMAIN` cho web và `api.books.YOUR_DOMAIN` cho API. Đây là các giá trị cần thay trong tài liệu; không dùng `example.com` để xin certificate thật.

Kết quả mong đợi: có AWS Console/MFA/budget và biết chi phí trước khi bấm Launch. Giá/credit tùy tài khoản, kiểm tra trực tiếp ở Billing/Calculator.

## 3. Tạo EC2 và quyền SSM

**AWS Console → IAM → Roles → Create role:**

1. Trusted entity **AWS service → EC2**.
2. Attach managed policy **AmazonSSMManagedInstanceCore**.
3. Tên `BookUsEc2SsmRole`. Role này gắn vào instance, không phải role deploy của GitHub.

**EC2 → Instances → Launch instances:**

1. Name `BookUs-demo`; AMI **Ubuntu Server24.04 LTS, 64-bit x86**, publisher Canonical. Không chọn ARM/Graviton vì SQL Server container yêu cầu x86_64.
2. Instance type **t3.large (2vCPU,8GiB)**. Đây là lựa chọn ổn định cho SQL+hai app trên một máy; t3.micro không phù hợp. Cấu hình CPU credits **Standard** nếu có, để tránh phí Unlimited bất ngờ; đổi tại Actions → Instance settings → Change credit specification nếu cần.
3. Create key pair RSA, tải `bookus-ec2.pem` về máy, giữ riêng ngoài repo. Không gửi key trong chat hoặc GitHub.
4. Network: default VPC/public subnet, Auto-assign public IP bật. Security Group mới `bookus-web`:
   - TCP22: **My IP** (`YOUR_PUBLIC_IP/32`), để SSH/SCP từ máy bạn.
   - TCP80 và443: `0.0.0.0/0` cho web/ACME. Chỉ thêm IPv6 nếu đã cấu hình đầy đủ DNS/network IPv6.
   - Không thêm inbound1433,8080 hay All traffic. GitHub deploy qua SSM, không cần SSH từ runner.
5. Storage gp3 **50GiB**, encryption bật. Hiểu rằng Delete on termination xóa cả Docker volumes trên disk đó; phải có backup riêng trước khi terminate.
6. Advanced details → IAM instance profile: `BookUsEc2SsmRole`; Metadata version: **IMDSv2 required**.
7. Xem Summary/giá rồi tự bấm Launch. Chờ Instance status checks đạt.
8. EC2 → Elastic IP addresses → Allocate → Associate vào instance để IP không đổi sau Stop/Start. Public IPv4/Elastic IP có thể tính phí cả khi chưa gắn; giải phóng khi không dùng.
9. Ghi lại `INSTANCE_ID` (`i-...`), `PUBLIC_IP`, Region, AWS Account ID. Không phải secrets, nhưng nhập chính xác.

**DNS ở nhà cung cấp domain:** tạo hai A records `books` và `api.books` cùng trỏ PUBLIC_IP. Ban đầu để DNS-only, không bật proxy CDN. Không thêm AAAA nếu EC2 chưa dùngIPv6. Chờ:

```powershell
# PowerShell trên Windows, thay domain của bạn
Resolve-DnsName books.YOUR_DOMAIN
Resolve-DnsName api.books.YOUR_DOMAIN
```

**Kết nối từ PowerShell:**

```powershell
ssh -i "$env:USERPROFILE\Downloads\bookus-ec2.pem" ubuntu@PUBLIC_IP
```

Lần đầu so fingerprint SSH với **EC2 → instance → Connect/console output** trước khi chấp nhận. Nếu lỗi permission key, giới hạn ACL file cho tài khoản Windows của bạn; không đưa key vào repo. Timeout: kiểm tra IP hiện tại, SG22/My IP và trạng thái instance, không mở22 cho toàn Internet.

## 4. Cài Docker/Compose và kiểm tra SSM

**EC2 terminal Ubuntu:** copy nguyên khối sau từ hướng dẫn cài bằng apt repository của Docker:

```bash
sudo apt-get update
sudo apt-get install -y ca-certificates curl python3
sudo install -m 0755 -d /etc/apt/keyrings
sudo curl -fsSL https://download.docker.com/linux/ubuntu/gpg -o /etc/apt/keyrings/docker.asc
sudo chmod a+r /etc/apt/keyrings/docker.asc
echo "deb [arch=$(dpkg --print-architecture) signed-by=/etc/apt/keyrings/docker.asc] https://download.docker.com/linux/ubuntu $(. /etc/os-release && echo "$VERSION_CODENAME") stable" | sudo tee /etc/apt/sources.list.d/docker.list >/dev/null
sudo apt-get update
sudo apt-get install -y docker-ce docker-ce-cli containerd.io docker-buildx-plugin docker-compose-plugin
sudo systemctl enable --now docker
sudo docker version
sudo docker compose version
sudo docker run --rm hello-world
sudo install -d -m 750 /opt/bookus /opt/bookus/releases
sudo install -d -o 10001 -g 0 -m 750 /opt/bookus/backups
```

Dùng `sudo` cho Docker; không cần thêm mọi user vào nhóm docker (nhóm này có quyền tương đương root). Không cài Docker trong container hoặc dùng `docker-compose` bản cũ.

```bash
# AMI Ubuntu AWS thường có SSM Agent dạng snap
sudo snap list amazon-ssm-agent
sudo snap start amazon-ssm-agent
sudo snap services amazon-ssm-agent
```

Nếu chưa có: `sudo snap install amazon-ssm-agent --classic`, rồi start. Trong AWS Console → **Systems Manager → Fleet Manager/Managed nodes**, instance phải Online. Nếu offline: kiểm tra instance role, outboundHTTPS443, đồng hồ hệ thống và agent; chưa bật CD khi chưa Online.

## 5. Registry và lần CI đầu tiên

Source repo đang cần quyền truy cập GitHub; không đổi repo/package sang public chỉ để deploy. Workflow dùng `GITHUB_TOKEN` tạm thời với `packages:write`, không PAT hardcode.

**GitHub → repo BookUs → Actions:**

1. Cho phép GitHub Actions trong Settings → Actions → General nếu đang disabled. Workflow tên **BookUs CI and EC2 deployment** chạy trên push `master` và PR vào `master`.
2. CI restore/build riêng hai project, chạy bộ kiểm tra deployment nhỏ, kiểm Compose/Caddy, build hai Linux images. Không chạy toàn bộ regression suite.
3. Chỉ sau tất cả kiểm tra đạt, image được push với tag **đầy đủ40 ký tự commit SHA**:
   - `ghcr.io/sup4756/bookus-backend:SHA`
   - `ghcr.io/sup4756/bookus-frontend:SHA`
4. GitHub profile/organization → Packages: kiểm tra hai package đã xuất hiện, giữ private. Trong Package settings → Manage Actions access, cấp repository BookUs quyền write nếu GitHub không tự liên kết. Lỗi `permission_denied: write_package`: kiểm tra quyền package và giới hạn organization.
5. Giữ repository variable **DEPLOY_ENABLED** chưa tạo hoặc `false`. Job deploy phải **Skipped**, chưa gọi AWS.

**Cho EC2 pull private GHCR:** GitHub avatar → Settings → Developer settings → Personal access tokens → Tokens(classic) → Generate. Chỉ scope **read:packages**, expiry ngắn phù hợp lịch demo; tài khoản token phải được đọc hai package. Authorize SSO nếu organization yêu cầu. Không cấp write/delete packages cho EC2.

**EC2 terminal:**

```bash
read -r -p 'GitHub username: ' GH_USER
read -r -s -p 'Read-only GHCR token: ' GHCR_TOKEN; echo
printf '%s' "$GHCR_TOKEN" | sudo docker login ghcr.io -u "$GH_USER" --password-stdin
unset GHCR_TOKEN
sudo chmod 600 /root/.docker/config.json
```

Token nằm trong Docker credentials của root, không trong `.env`, source hoặc SSM command. Không copy `/root/.docker/config.json` lên Git. Khi token hết hạn, đăng nhập lại bằng lệnh trên. Pull401: kiểm tra scope, package access, expiry/SSO; không làm package public để chữa lỗi.

## 6. Chuyển bộ file triển khai sang EC2 lần đầu

**PowerShell tại root BookUs, sau khi CI đã publish image thành công:**

```powershell
git branch --show-current
git status --short
$releaseSha = git rev-parse HEAD
New-Item -ItemType Directory -Force artifacts/cloud-transfer | Out-Null
tar -czf artifacts/cloud-transfer/release.tgz docker-compose.yml deploy/Caddyfile deploy/deploy.sh deploy/compose.sh deploy/backup.sh deploy/create-app-login.sh deploy/restore.sql.example deploy/validate-env.py
scp -i "$env:USERPROFILE\Downloads\bookus-ec2.pem" artifacts/cloud-transfer/release.tgz ubuntu@PUBLIC_IP:~/release.tgz
```

`releaseSha` phải là SHA đã có hai image trên GHCR. Nếu local có thay đổi chưa commit thì dừng đóng gói, không gán source chưa commit vào SHA cũ.

**EC2 terminal, thay SHA dưới đây:**

```bash
SHA=REPLACE_WITH_FULL_40_CHARACTER_SHA
sudo install -d -m 755 "/opt/bookus/releases/$SHA"
sudo tar -xzf "$HOME/release.tgz" -C "/opt/bookus/releases/$SHA"
sudo chmod 755 "/opt/bookus/releases/$SHA/deploy/"*.sh
sudo ln -sfn "/opt/bookus/releases/$SHA" /opt/bookus/current
```

Tạo `/opt/bookus/.env` bằng `sudoedit /opt/bookus/.env`, dựa trên `deploy/.env.example` trong repo. Điền domain/email/SHA và secrets riêng; IMAGE_PREFIX=`ghcr.io/sup4756/bookus`. Sinh **riêng từng giá trị** bằng:

```bash
printf 'Aa1'; openssl rand -hex 24   # SQL_SA_PASSWORD, lặp lại cho SQL_APP_PASSWORD
openssl rand -hex 48                # JWT_SIGNING_KEY
sudo chmod 600 /opt/bookus/.env
```

Không dùng nguyên `REPLACE_...`. Mật khẩu app20–128 ký tự thuộc `A-Za-z0-9_@%+=!.-` để script tạo login xử lý an toàn; cách sinh trên đáp ứng. Không dùng cùng SQL/app/JWT secret. Secrets không truyền qua git/GitHub variables. Chỉ Backend/migration có secret tương ứng; Frontend không nhận SQL/JWT signing key/VNPAY HashSecret.

## 7. Backup BookUs_Demo trên Windows — không sửa database

Local source đang có catalog57 sách được duyệt, các ID lịch sử ẩn vẫn được giữ. **Không dùng backup cũ trước khi nhập catalog, không dùng BookUs_VnpaySandbox_*.** Trước backup, dừng thao tác demo/ghi dữ liệu để bộ DB và ảnh đồng nhất.

**PowerShell tại root repo:**

```powershell
$transferDir = (New-Item -ItemType Directory -Force artifacts/cloud-transfer).FullName
$cloudBackup = Join-Path $transferDir 'BookUs_Demo.bak'
$sqlConnection = New-Object System.Data.SqlClient.SqlConnection('Server=(localdb)\MSSQLLocalDB;Database=master;Trusted_Connection=True;TrustServerCertificate=True')
try {
  $sqlConnection.Open()
  $command = $sqlConnection.CreateCommand()
  $command.CommandTimeout = 300
  $command.CommandText = "BACKUP DATABASE [BookUs_Demo] TO DISK=N'" + $cloudBackup.Replace("'","''") + "' WITH COPY_ONLY, INIT, CHECKSUM; RESTORE VERIFYONLY FROM DISK=N'" + $cloudBackup.Replace("'","''") + "' WITH CHECKSUM;"
  [void]$command.ExecuteNonQuery()
} finally { $sqlConnection.Dispose() }
Get-FileHash $cloudBackup -Algorithm SHA256
tar -czf artifacts/cloud-transfer/images.tgz -C wwwroot images
Get-FileHash artifacts/cloud-transfer/images.tgz -Algorithm SHA256
scp -i "$env:USERPROFILE\Downloads\bookus-ec2.pem" $cloudBackup artifacts/cloud-transfer/images.tgz ubuntu@PUBLIC_IP:~/
```

Đây là backup full COPY_ONLY, không reset/migrate DB; `INIT` chỉ ghi đè file **backup cùng tên trong artifacts**, không ghi đè database. Đổi tên file nếu cần giữ bản backup cũ. Express/LocalDB không dùng tùy chọn backup compression. File `.bak` chứa tài khoản/password hashes/lịch sử: giữ riêng, không upload GitHub hoặc bucket public.

Ghi số đếm nguồn bằng SSMS/Visual Studio SQL query để so sau restore:

```sql
USE BookUs_Demo;
SELECT SERVERPROPERTY('ProductVersion') AS EngineVersion;
SELECT COUNT(*) AS Books FROM Books;
SELECT COUNT(*) AS Users FROM AspNetUsers;
SELECT COUNT(*) AS Orders FROM Orders;
SELECT COUNT(*) AS Payments FROM PaymentTransactions;
SELECT COUNT(*) AS AppliedMigrations FROM __EFMigrationsHistory;
```

Không yêu cầu tổng Books đúng57: DB còn các bản ghi lịch sử ẩn. Mốc trước đó có65 bản ghi; dùng số đếm thực tế lúc backup và kiểm tra catalog sau restore, không thay dữ liệu cho khớp số.

Chờ xử lý xong giao dịch đang thanh toán trước khi chốt backup/cutover; không vừa ghi DB local vừa nghiệm thu DB cloud. Sau cutover, cloud là nơi ghi dữ liệu demo chính; CI/CD chỉ đồng bộ **code/image**, không đồng bộ các chỉnh sửa dữ liệu local lên cloud. Không restore backup local đè dữ liệu cloud đang phát sinh. Việc đổi URL IPN cần thực hiện có chủ đích cùng thời điểm chuyển môi trường, không tiếp tục dùng ngrok cho giao dịch tạo trên cloud.

## 8. Khởi SQL Server và restore trên EC2

**EC2 terminal:**

```bash
sudo /opt/bookus/current/deploy/compose.sh config --quiet
sudo /opt/bookus/current/deploy/compose.sh pull sqlserver backend frontend proxy
sudo /opt/bookus/current/deploy/compose.sh up -d --wait --wait-timeout 180 sqlserver
sha256sum "$HOME/BookUs_Demo.bak" "$HOME/images.tgz"
# So hai checksum với PowerShell trước khi tiếp tục
sudo install -o 10001 -g 0 -m 640 "$HOME/BookUs_Demo.bak" /opt/bookus/backups/BookUs_Demo.bak
sudo /opt/bookus/current/deploy/compose.sh exec -T sqlserver bash -c 'SQLCMDPASSWORD="$MSSQL_SA_PASSWORD" /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -Q "RESTORE FILELISTONLY FROM DISK=N'\''/var/opt/mssql/backup/BookUs_Demo.bak'\''"'
```

Trong output FILELISTONLY, lấy **LogicalName** của dòng Type=D và Type=L, không đoán tên. Copy template vào file private:

```bash
sudo cp /opt/bookus/current/deploy/restore.sql.example /opt/bookus/restore.sql
sudoedit /opt/bookus/restore.sql
# Thay REPLACE_DATA_LOGICAL_NAME và REPLACE_LOG_LOGICAL_NAME đúng output
sudo cat /opt/bookus/restore.sql | sudo /opt/bookus/current/deploy/compose.sh exec -T sqlserver bash -c 'SQLCMDPASSWORD="$MSSQL_SA_PASSWORD" /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b'
sudo /opt/bookus/current/deploy/create-app-login.sh
```

Script restore **từ chối khi BookUs_Demo đã tồn tại**, không dùng WITH REPLACE. Nếu đã tồn tại, dừng và xác định DB cloud hiện có; không drop để chạy lại. Lỗi version: image phải cùng/higher major nguồn17.x. Lỗi file/permission: kiểm `/opt/bookus/backups`, owner10001, tên file/case Linux. Lỗi login app: chạy create-app-login sau restore để sửa mapping SID; app chỉ db_datareader/db_datawriter/EXECUTE, không sa/db_owner.

Đưa ảnh hiện tại lên persistent volume:

```bash
sudo /opt/bookus/current/deploy/compose.sh run --rm --no-deps --user 0 --entrypoint sh backend -c 'mkdir -p /data/media/images && chown -R 1654:1654 /data/media'
# Lần nhập đầu tiên, trước khi mở website; giữ nguyên mọi đường dẫn images/ trong tar
sudo cat "$HOME/images.tgz" | sudo /opt/bookus/current/deploy/compose.sh run --rm --no-deps -T --user 0 --entrypoint sh backend -c 'tar -xzf - -C /data/media && chown -R 1654:1654 /data/media'
```

Ảnh cloud ở volume `bookus_media`, path `/data/media/images`. Backend entrypoint chỉ bổ sung file đóng gói còn thiếu, không ghi đè upload đã tồn tại. Lần đồng bộ ảnh sau này cần duyệt file trùng trước khi ghi đè; không chạy lại import tar mù khi cloud đã có upload mới.

## 9. Migration và deploy lần đầu

Source code và database là hai vòng đời riêng. CI/CD **không seed/reset/restore lại DB mỗi lần push**. Deploy tự kiểm pending migration và dừng trước khi thay app nếu cần nâng DB.

**EC2 terminal:**

```bash
sudo /opt/bookus/current/deploy/compose.sh run --rm --no-deps backend --Database:CheckMigrations=true
```

Nếu có pending: đọc migration trong source; backup cloud một lần rồi nâng cấp có chủ đích:

```bash
sudo /opt/bookus/current/deploy/backup.sh
sudo /opt/bookus/current/deploy/compose.sh run --rm migrate
sudo /opt/bookus/current/deploy/compose.sh run --rm --no-deps backend --Database:CheckMigrations=true
```

Service migrate dùng SQL sa riêng, chỉ Migrate, không Identity/demo seed. Startup app bình thường dùng tài khoản app hạn chế và không migrate. Không sửa migration đã chạy trên cloud; tạo migration mới cho thay đổi tiếp theo. Migration phá dữ liệu cần đánh giá/backup thủ công; không bật tự động bằng cách bỏ guard.

```bash
# Dùng đúng SHA đã publish GHCR, không lấy chữ SHA nguyên văn
sudo bash /opt/bookus/current/deploy/deploy.sh /opt/bookus FULL_40_CHARACTER_SHA ghcr.io/sup4756/bookus
sudo /opt/bookus/current/deploy/compose.sh ps
```

Caddy lấy certificate tự động khi DNS đúng và80/443 mở. Browser vào HTTPS web domain; API domain `/health` và `/version` phải hoạt động, các `/api/admin/...` từ Internet phải404. Frontend gọi toàn API qua Caddy trong network, SQL không publish port. Deploy báo `DEPLOYED <SHA>` khi cả health và version của hai app đạt; lỗi sẽ cố phục hồi image trước đó, không đảo migration DB.

## 10. Cấu hình VNPAY Sandbox trên cloud

**Ở cổng/email quản lý VNPAY Sandbox:** đăng ký/cập nhật:

- IPN: `https://api.books.YOUR_DOMAIN/api/payments/vnpay/ipn`.
- Return: `https://books.YOUR_DOMAIN/Orders/PaymentReturn`.
- Payment URL vẫn `https://sandbox.vnpaytest.vn/paymentv2/vpcpay.html`; không dùng ngrok hoặc localhost trên cloud.

Điền TmnCode/HashSecret vào `/opt/bookus/.env` bằng sudoedit, rồi restart Backend với deploy script (giữ nguyên IMAGE_TAG). Không đưa HashSecret vào GitHub Actions logs/URL/chat. Public unsigned IPN phải trả RspCode97; đừng gọi đó là thanh toán thành công. Chỉ nghiệm thu giao dịch Sandbox sau khi merchant chấp nhận URL mới và bạn chủ động thanh toán. Return verified không tự ghi Paid, IPN vẫn xác minh chữ ký/số tiền/reference.

```bash
curl --fail https://api.books.YOUR_DOMAIN/api/payments/vnpay/ipn
curl -o /dev/null -s -w '%{http_code}\n' https://api.books.YOUR_DOMAIN/api/auth/me
# Mong đợi lần lượt RspCode97 và HTTP404
```

## 11. Bật CD bằng OIDC và SSM

**GitHub → Settings → Environments → New environment → `production`:** chỉ cho branch `master` deploy. Nếu muốn tự deploy mọi push thành công, không đặt required reviewer cho mỗi lần deploy. Giữ branch protection/PR phù hợp nhóm ở Settings → Branches/Rules nếu có.

**GitHub → Actions → BookUs CI and EC2 deployment → Run workflow:** chọn branch master, `inspect_oidc=true`, `deploy=false`. Mở log job oidc-info, copy đúng **sub**. Chỉ log sub/aud/IDs, tuyệt đối không lấy/log token. GitHub hiện có định dạng sub dùng immutable owner/repo IDs cho một số repository; **không tự đoán sub theo ví dụ cũ**.

**AWS IAM Console:**

1. Identity providers → Add provider → OpenID Connect. URL `https://token.actions.githubusercontent.com`, audience `sts.amazonaws.com`.
2. Roles → Create role → Web identity → provider vừa tạo. Tên `BookUsGithubDeployRole`.
3. Trust relationships → Edit trust policy: dùng `deploy/iam-trust-policy.json.example`, thay AWS Account ID và nguyên sub từ diagnostics. Chỉ sub của repo này/environment production được phép.
4. Permissions → Add permissions → Create inline policy → JSON: dùng `deploy/iam-deploy-policy.json.example`, thay REGION, ACCOUNT_ID, INSTANCE_ID. Quyền SendCommand chỉ instance đó và document AWS-RunShellScript; GetCommandInvocation cần resource `*`. Không cấp AdministratorAccess/EC2FullAccess cho GitHub.
5. Copy Role ARN. Role SSM của EC2 ở bước3 vẫn là role khác.

**GitHub → Settings → Environments → production → Environment variables:**

| Variable | Giá trị bạn điền |
|---|---|
| AWS_ROLE_ARN | ARN BookUsGithubDeployRole |
| AWS_REGION | ap-southeast-1 |
| EC2_INSTANCE_ID | i-... của BookUs-demo |

**Settings → Secrets and variables → Actions → Variables (Repository):** tạo `DEPLOY_ENABLED=true` **chỉ sau khi deploy tay/restore/DNS/SSM/GHCR đều đạt**. Trước đó để false hoặc không tạo.

Không cần AWS_ACCESS_KEY_ID/AWS_SECRET_ACCESS_KEY/SSH_PRIVATE_KEY trong GitHub Secrets. GITHUB_TOKEN được GitHub cấp tự động cho job publish. EC2 dùng PAT read:packages đã nhập riêng ở Docker login, không gửi PAT trong SSM command. Deployment bundle chỉ chứa Compose/Caddy/scripts từ commit, không toàn repo/AI, không private `.env`.

**Chạy thử CD thủ công:** Actions → workflow → Run workflow master, `deploy=true`, `inspect_oidc=false`. CI phải xanh rồi job deploy mới chạy. Mong đợi SSM command Success, health/version đúng SHA. Khi đã bật, mỗi push master tự CI→publish→deploy; CI đỏ thì deploy không chạy, phiên bản cloud trước đó được giữ.

## 12. Quy trình làm việc hằng ngày

**PowerShell tại root repo:**

```powershell
git branch --show-current
git status --short
git fetch origin master
git log --oneline --left-right HEAD...origin/master
# Nếu đang master, working tree sạch và chỉ bị behind:
git pull --ff-only origin master

# Sau khi sửa code: xem diff, stage đúng file (thay các path ví dụ)
git diff -- Frontend/Pages/Books/Details.cshtml
git add -- Frontend/Pages/Books/Details.cshtml
git diff --cached --stat
git diff --cached
# Không stage .env, appsettings.Local.json, .bak, artifacts, key hoặc mật khẩu
git commit -m "Describe the actual change"
git push origin HEAD:refs/heads/master
git fetch origin master
git rev-parse HEAD
git rev-parse origin/master
git status --short --branch
```

Nếu branch không phải master hoặc có commit hai phía, **không push HEAD sang master một cách mù**. Không reset/stash/force push để làm sạch. Giữ thay đổi, tạo checkpoint riêng nếu cần rồi giải quyết conflict có chủ đích. `git add .` dễ đưa file ngoài scope vào commit nên không dùng trong quy trình này.

**GitHub:** Actions → workflow run có SHA vừa push → xem ci/publish/deploy. Xanh không tự có nghĩa DB/catalog đã đúng; kiểm website:

```powershell
$expectedSha = git rev-parse HEAD
Invoke-RestMethod https://books.YOUR_DOMAIN/version
Invoke-RestMethod https://api.books.YOUR_DOMAIN/version
Invoke-RestMethod https://books.YOUR_DOMAIN/health
# revision hai app phải bằng expectedSha, không chỉ thấy trang web cũ
```

Kiểm catalog/ảnh, đăng nhập và một luồng nghiệp vụ ảnh hưởng bởi thay đổi. Khi chỉ đổi code, dữ liệu SQL/ảnh upload vẫn ở volumes cũ. Nếu thay schema, CD chặn pending; thực hiện backup/migration tay ở bước9 bằng release/image mới trước khi chạy lại deploy. Không chép lại DB local đè DB cloud sau mỗi commit.

## 13. Log, restart, rollback và lỗi thường gặp

**EC2 terminal:**

```bash
sudo /opt/bookus/current/deploy/compose.sh ps
sudo /opt/bookus/current/deploy/compose.sh logs --tail=100 backend frontend proxy sqlserver
sudo /opt/bookus/current/deploy/compose.sh restart backend frontend
sudo cat /opt/bookus/active-release.env  # chỉ SHA/prefix, không chứa secrets
sudo docker volume ls --filter name=bookus
```

Không chia sẻ nguyên `.env`, `docker inspect` toàn bộ env hay `docker compose config` không có `--quiet`; chúng có thể hiện secrets. Log app không bật sensitive logging. Docker logs quay vòng10MB×3 mỗi service.

| Lỗi | Thao tác |
|---|---|
| Push rejected/non-fast-forward | `git fetch origin master`, `git log --oneline --left-right HEAD...origin/master`; giữ checkpoint, giải quyết merge/conflict trước push. Không force push. |
| Push workflow bị từ chối thiếu workflow scope | Cập nhật quyền đăng nhập GitHub/Git Credential Manager cho repo/workflow trên máy, rồi push lại; không chép token vào URL remote. |
| CI restore/build đỏ | Mở step đỏ, sửa đúng lỗi trên local rồi commit/push. Không tắt test, bỏ step hoặc bật deploy để vượt CI. |
| GHCR401/denied | Kiểm package access, token read:packages trên EC2 và GITHUB_TOKEN packages:write trong workflow. Không public hóa package để tránh auth. |
| CD Skipped | Kiểm DEPLOY_ENABLED repository variable=true, branch master, CI xanh; workflow_dispatch phải chọn deploy=true. |
| OIDC AccessDenied | So trust subject với diagnostics thực tế, environment production và audience sts.amazonaws.com; kiểm ARN/Region. Không thay bằng quyền admin rộng. |
| SSM offline/InvalidInstanceId | Kiểm đúng region/instance role/agent/outbound443 trong Fleet Manager. Không mở SSH toàn Internet. |
| Pending migrations | Deploy dừng trước thay app; dùng image/release mới, backup cloud, chạy migrate có chủ đích rồi retry. |
| SQL login failed18456 | Restore xong chạy create-app-login; kiểm SQL_APP_PASSWORD và root Docker env cũ. Đổi password trong .env không tự đổi SQL login đã tồn tại; cần ALTER LOGIN thủ công bằng admin sau khi backup. |
| SQL unhealthy/OOM | `logs sqlserver`, kiểm8GiBRAM và disk. Không đổi volume để làm mới DB; không dùng micro. |
| HTTPS/Caddy cấp cert lỗi | Kiểm hai A record, không AAAA sai, SG80/443, không CDN proxy, email/domain thật; xem logs proxy. Đừng dùng curl -k hoặc tắt HTTPS. |
| Frontend503 khi gọi API | Kiểm alias API_DOMAIN trên proxy, certificate public hợp lệ, proxy172.30.0.10/frontend172.30.0.20, AllowedHosts, health Backend/SQL. |
| Ảnh404 trên Linux | So đúng case/path trong DB với volume media; kiểm tar có thư mục images/ ở gốc. Không thay toàn catalog để chữa path. |
| Cloud vẫn phiên bản cũ | So /version với SHA; kiểm ci/deploy job và active-release.env. BrowserCtrl+F5; đừng chỉ kiểm homepage cache. |
| Đăng xuất sau redeploy | Giới hạn session memory đã nêu; đăng nhập lại. Không reset DB để chữa session. |

**Rollback app, không rollback DB tự động:**

```bash
sudo cat /opt/bookus/previous-release.env
# Điền SHA/prefix vừa đọc; release cũ còn ở /opt/bookus/releases
sudo bash /opt/bookus/releases/PREVIOUS_SHA/deploy/deploy.sh /opt/bookus PREVIOUS_SHA ghcr.io/sup4756/bookus
```

Chỉ rollback app nếu schema hiện tại tương thích app cũ. Nếu migration phá tương thích, dừng để xử lý dữ liệu có kế hoạch; không tự chạy Down/drop/restore đè dữ liệu mới. Cách khác cho code lỗi: PowerShell `git revert BAD_COMMIT_SHA`, xem diff, `git push origin HEAD:refs/heads/master` để CI/CD triển khai commit sửa ngược có lịch sử. Revert source không tự hoàn tác schema.

Khi **CD phiên bản mới** bị chặn do pending migration, `/opt/bookus/current` vẫn chỉ bản cũ. Backup bằng helper hiện tại, nhưng chạy migration bằng **image và Compose của NEW_SHA**, không chạy nhầm image cũ:

```bash
sudo /opt/bookus/current/deploy/backup.sh
sudo env IMAGE_TAG=NEW_FULL_40_CHARACTER_SHA IMAGE_PREFIX=ghcr.io/sup4756/bookus docker compose -p bookus --env-file /opt/bookus/.env -f /opt/bookus/releases/NEW_FULL_40_CHARACTER_SHA/docker-compose.yml run --rm migrate
# Sau khi thành công: chạy lại workflow deploy hoặc deploy.sh cho NEW_SHA
```

Trước khi mở demo cho người ngoài, không tiếp tục dùng mật khẩu demo được ghi trong tài liệu/source cũ. Bằng giao diện hiện có: đăng ký tài khoản riêng với mật khẩu mới; đăng nhập admin cũ → Tài khoản → gán Admin cho tài khoản mới (bỏ Customer nếu không muốn quyền mua); xác nhận đăng nhập quản trị bằng tài khoản mới rồi mới khóa các tài khoản demo có mật khẩu đã chia sẻ. Tạo tài khoản Staff/Moderator mới tương tự nếu cần. Thao tác khóa giữ nguyên lịch sử/quan hệ, không xóa dữ liệu. Không khóa quản trị cuối cùng; nên chuẩn bị các tài khoản riêng trước khi chuyển DB hoặc giữ quyền truy cập web tạm thời chỉ cho IP của bạn trong giai đoạn thiết lập. Hiện giao diện không có luồng đổi mật khẩu, nên không coi sửa Demo.Password trong cấu hình là đổi mật khẩu tài khoản đã có.

## 14. Backup định kỳ và dừng/xóa tài nguyên

Trước migration/buổi nghiệm thu quan trọng, chạy backup.sh và copy `.bak` cùng ảnh/keys ra nơi riêng có kiểm soát. Backup cùng EC2 không bảo vệ khi disk/instance bị xóa. Chỉ tạo snapshot/S3/private backup khác khi bạn chấp nhận chi phí; không tự tạo trong workflow.

Để tạm dừng: đặt GitHub `DEPLOY_ENABLED=false` trước. EC2 Console → Instance state → Stop instance. Disk EBS/IPv4/snapshot vẫn có thể tính phí. Không Stop đúng lúc đang có giao dịch cần nhận IPN.

Để xóa hẳn: kiểm đã backup và tải ra ngoài, tắt CD; EC2 → Terminate; kiểm Volumes/Snapshots còn lại, Elastic IP → Disassociate/Release, DNS records, IAM deploy role/SSM role, GitHub environment/tokenreadpackages và private packages không dùng. Chỉ xóa disk/volume sau khi tự xác nhận mất dữ liệu là chấp nhận được. Kiểm Billing vài ngày sau; budget alert không tự cleanup.

## 15. Tài liệu chính thức đã đối chiếu

- [AWS EC2: cấu hình instance](https://docs.aws.amazon.com/AWSEC2/latest/UserGuide/ec2-instance-launch-parameters.html), [Security Groups](https://docs.aws.amazon.com/AWSEC2/latest/UserGuide/creating-security-group.html), [AWS Budgets](https://docs.aws.amazon.com/cost-management/latest/userguide/budgets-create.html), [Pricing Calculator](https://calculator.aws/).
- [SSM Agent và quyền kết nối](https://docs.aws.amazon.com/systems-manager/latest/userguide/systems-manager-setting-up-messageAPIs.html), [Run Command](https://docs.aws.amazon.com/systems-manager/latest/userguide/run-command.html).
- [GitHub publish container images](https://docs.github.com/en/actions/tutorials/publish-packages/publish-docker-images), [OIDC với AWS, lưu ý subject/immutable IDs](https://docs.github.com/en/actions/how-tos/secure-your-work/security-harden-deployments/oidc-in-aws), [GHCR authentication](https://docs.github.com/en/packages/working-with-a-github-packages-registry/working-with-the-container-registry).
- [Docker Engine Ubuntu](https://docs.docker.com/engine/install/ubuntu/), [Compose plugin](https://docs.docker.com/compose/install/linux/), [Volumes](https://docs.docker.com/engine/storage/volumes/).
- [Microsoft SQL Server Linux containers](https://learn.microsoft.com/en-us/sql/linux/quickstart-install-connect-docker?view=sql-server-ver17), [Windows→Linux backup/restore](https://learn.microsoft.com/en-us/sql/linux/migrate/restore-database?view=sql-server-ver17), [ASP.NET Core forwarded headers](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/proxy-load-balancer?view=aspnetcore-10.0), [Data Protection trong container](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/configuration/overview?view=aspnetcore-10.0), [Caddy matchers](https://caddyserver.com/docs/caddyfile/matchers).

Console/giá/quyền có thể đổi theo tài khoản/Region; nếu nhãn UI khác, đối chiếu trang chính thức tương ứng, không bỏ qua guard bảo mật để chạy cho được.
