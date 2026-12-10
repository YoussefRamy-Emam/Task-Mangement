@echo off
:: تشغيل نافذة التحميل الرسومية وإخفاء الشاشة السوداء تماماً
powershell -WindowStyle Hidden -NoProfile -ExecutionPolicy Bypass -File "%~dp0SplashLoader.ps1"
exit