#pragma once
// Kamera Jernih HD: a bounded read, never a previous sample.
class FrameGenerator {
    static constexpr DWORD Size = 1280*720*3/2;
    wil::unique_hfile pipe;
    wil::unique_handle ready{ CreateEventW(nullptr, TRUE, FALSE, nullptr) };
    bool Receive(BYTE* bytes) {
        if (!ready) return false;
        if (!pipe) pipe.reset(CreateFileW(LR"(\\.\pipe\KameraJernihHD.8bd55803)",
            GENERIC_READ, 0, nullptr, OPEN_EXISTING,
            FILE_FLAG_OVERLAPPED | SECURITY_SQOS_PRESENT | SECURITY_IDENTIFICATION, nullptr));
        if (!pipe) return false;
        DWORD left=Size;
        auto deadline=GetTickCount64()+180;
        while (left) {
            OVERLAPPED op{};
            op.hEvent=ready.get();
            ResetEvent(op.hEvent);
            DWORD count=0;
            if (!ReadFile(pipe.get(),bytes,left,&count,&op)) {
                if (GetLastError()!=ERROR_IO_PENDING) return false;
                auto now=GetTickCount64();
                if (now>=deadline || WaitForSingleObject(op.hEvent,DWORD(deadline-now))!=WAIT_OBJECT_0) {
                    CancelIoEx(pipe.get(),&op);
                    GetOverlappedResult(pipe.get(),&op,&count,TRUE);
                    return false;
                }
                if (!GetOverlappedResult(pipe.get(),&op,&count,FALSE)) return false;
            }
            if (!count || count>left) return false;
            bytes+=count;
            left-=count;
        }
        return true;
    }
public:
    void Close() { pipe.reset(); }
    HRESULT Fill(IMFSample* sample) {
        wil::com_ptr_nothrow<IMFMediaBuffer> buffer;
        RETURN_IF_FAILED(sample->GetBufferByIndex(0,&buffer));
        BYTE* data=nullptr;
        DWORD capacity=0;
        RETURN_IF_FAILED(buffer->Lock(&data,&capacity,nullptr));
        auto unlock=wil::scope_exit([&]{ buffer->Unlock(); });
        RETURN_HR_IF(MF_E_BUFFERTOOSMALL,capacity<Size);
        if (!Receive(data)) {
            Close();
            memset(data,16,1280*720);
            memset(data+1280*720,128,Size-1280*720);
            Sleep(33);
        }
        return buffer->SetCurrentLength(Size);
    }
};
