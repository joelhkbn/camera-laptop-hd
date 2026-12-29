#include <windows.h>
#include <mfapi.h>
#include <mfvirtualcamera.h>
#include <stdio.h>
#include <wrl/client.h>

int main() {
    HRESULT hr=CoInitializeEx(nullptr,COINIT_MULTITHREADED);
    if (FAILED(hr)) return 1;
    hr=MFStartup(MF_VERSION);
    if (FAILED(hr)) return 2;
    Microsoft::WRL::ComPtr<IMFVirtualCamera> camera;
    hr=MFCreateVirtualCamera(MFVirtualCameraType_SoftwareCameraSource, MFVirtualCameraLifetime_Session,
        MFVirtualCameraAccess_CurrentUser,L"Kamera Jernih HD",
        L"{8BD55803-225A-4BD8-88D3-2AE1BA011881}",nullptr,0,&camera);
    if (SUCCEEDED(hr)) hr=camera->Start(nullptr);
    printf("%08X\n",(unsigned)hr);
    fflush(stdout);
    if (SUCCEEDED(hr)) {
        getchar(); // EOF also ends the session if the controller exits.
        hr=camera->Remove();
    }
    camera.Reset();
    MFShutdown();
    CoUninitialize();
    return FAILED(hr) ? 3 : 0;
}
