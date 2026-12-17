# Chạy ứng dụng với log chi tiết (thường dùng Serilog trong code của bạn)
run:
	dotnet run --project API --configuration Debug

# Build kèm theo thông báo mức độ chi tiết (Minimal/Normal/Detailed)
build:
	dotnet build -v m

clean:
	dotnet clean

reset:
	dotnet clean
	dotnet build
# Thêm cờ --verbose để xem lệnh SQL "bay" vào database
update-db:
	dotnet ef database update --project Infrastructure --startup-project API --verbose

# Thêm cờ --verbose để xem quá trình quét Entity
add-Migration:
	dotnet ef migrations add $(name) --project Infrastructure --startup-project API --verbose

# Xóa database kèm xác nhận chi tiết
delete-db:
	dotnet ef database drop -f --project Infrastructure --startup-project API --verbose

# Lệnh reset bao gồm cả dọn dẹp migration cũ (nếu bạn muốn làm lại từ đầu)
reset-db:
	dotnet ef database drop -f --project Infrastructure --startup-project API
	dotnet ef database update --project Infrastructure --startup-project API
remove-db:
	dotnet ef migrations remove --project Infrastructure --startup-project API
check-dirty:
	git diff --quiet || (echo "⚠️ You have unsaved/unstaged changes!" && exit 1)

update-API-db:
	dotnet ef migrations add $(name) --project Infrastructure --startup-project API --verbose
	dotnet ef database update --project Infrastructure --startup-project API --verbose
	dotnet run --project API --configuration Debug
safe-run:
	dotnet clean
	dotnet build || exit 1
	dotnet run --project API

script-db:
	dotnet ef migrations script --project Infrastructure --startup-project API -o database.sql

struct:
	powershell -NoProfile -Command "Get-ChildItem -Recurse -Force | Where-Object { $$_.FullName -notmatch '\\(bin|obj|Debug|Release|\.github|\.postman|postman|\.gitignore|\.git)(\\|$$)' } | Select-Object -ExpandProperty FullName | Out-File structure.txt"

# ---------------------------------------------------------------------------
# Stress test API Notify (chi tiết: tests/Payment/Notify/payment-api-NOTIFY-test.md, mục 5)
# Chạy bằng: mingw32-make stress-db   (một lần, tạo database Photobooth_Stress)
#            mingw32-make stress-api  (cửa sổ 1: API trên database stress, tự đặt khoá và chuỗi kết nối)
#            mingw32-make stress-01 N=50   (cửa sổ 2: kịch bản 01..07; N = số request/payment)
#            mingw32-make stress-all N=200
#            mingw32-make stress-clean     (xoá dữ liệu do tool tạo)
STRESS = powershell -NoProfile -ExecutionPolicy Bypass -File tools/stress.ps1
N ?= 200

stress-db:
	$(STRESS) db-create

stress-api:
	$(STRESS) api

stress-ramp:
	$(STRESS) run 01 --ramp 10,50,200,500

stress-clean:
	$(STRESS) clean

stress-%:
	$(STRESS) run $* --n $(N)
