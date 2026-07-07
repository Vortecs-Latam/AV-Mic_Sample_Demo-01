@echo off
setlocal

echo ==========================================
echo Avecion Android Release Build
echo ==========================================

set KEYSTORE=D:\Desarrollo\VORTECS\Avecion\avecion-demo01-release2.keystore
set ALIAS=avecion02key
set PASS=rceX1M2g2

if exist bin rd /s /q bin
if exist obj rd /s /q obj

dotnet publish ^
-f net10.0-android ^
-c Release ^
-p:AndroidPackageFormat=apk ^
-p:AndroidKeyStore=true ^
-p:AndroidSigningKeyStore="%KEYSTORE%" ^
-p:AndroidSigningKeyAlias="%ALIAS%" ^
-p:AndroidSigningStorePass="%PASS%" ^
-p:AndroidSigningKeyPass="%PASS%"

if errorlevel 1 (
    echo Build FAILED.
    pause
    exit /b 1
)

echo ==========================================
echo Avecion Android Signature v1,v2,v3
echo ==========================================

C:\"Program Files (x86)"\Android\android-sdk\build-tools\36.0.0\apksigner.bat sign --ks "D:\Desarrollo\VORTECS\Avecion\avecion-demo01-release2.keystore" --ks-key-alias "avecion02key" --ks-pass pass:rceX1M2g2 --key-pass pass:rceX1M2g2 --v1-signing-enabled true --v2-signing-enabled true --v3-signing-enabled true --out "M:\DL\newSigned.apk" "D:\Desarrollo\VORTECS\Avecion\Mic Sample Demo 01\Mic Sample Demo 01\bin\Release\net10.0-android\com.avecion.mic_sample_demo-Signed.apk"

echo.
echo ==========================================
echo Verifying APKs...
echo ==========================================

"C:\Program Files (x86)\Android\android-sdk\build-tools\36.0.0\apksigner.bat" verify --verbose --print-certs ^
bin\Release\net10.0-android\com.avecion.mic_sample_demo-Signed.apk

"C:\Program Files (x86)\Android\android-sdk\build-tools\36.0.0\apksigner.bat" verify --verbose --print-certs ^
M:\DL\newSigned.apk

echo.
echo ==========================================
echo Done.
pause