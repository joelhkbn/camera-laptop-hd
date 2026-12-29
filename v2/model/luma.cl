// Satu item bekerja pada satu blok luma 2x2 dari kamera target.
__kernel void pool(__global const uchar *src, __global float *low) {
    int x=get_global_id(0), y=get_global_id(1), p=2560*y+2*x;
    low[640*y+x]=0.25f*(src[p]+src[p+1]+src[p+1280]+src[p+1281]);
}

// Konvolusi 7x7, dua konvolusi 1x1, lalu empat keluaran subpiksel.
// Tata letak parameter mengikuti train.py, dengan bias di akhir tiap lapisan.
__kernel void restore(__global const uchar *src, __global const float *low,
                      __constant const float *w, __global uchar *dst) {
    int x=get_global_id(0), y=get_global_id(1), p=2560*y+2*x;
    float center=low[640*y+x];
    float4 a[8], b[6];
    #pragma unroll
    for(int j=0;j<8;j++) a[j]=vload4(j,w+1568);
    for(int i=0;i<49;i++){
        int row=clamp(y+i/7-3,0,359),col=clamp(x+i%7-3,0,639);
        float value=(low[row*640+col]-center)*(1.f/32.f);
        #pragma unroll
        for(int j=0;j<8;j++) a[j]=fma((float4)value,vload4(j,w+32*i),a[j]);
    }
    #pragma unroll
    for(int j=0;j<6;j++) b[j]=vload4(j,w+2368);
    #pragma unroll
    for(int i=0;i<32;i++){
        float value=fmax(a[i/4][i%4],0.f);
        #pragma unroll
        for(int j=0;j<6;j++) b[j]=fma((float4)value,vload4(j,w+1600+24*i),b[j]);
    }
    float4 residual=vload4(0,w+2488);
    #pragma unroll
    for(int i=0;i<24;i++)
        residual=fma((float4)fmax(b[i/4][i%4],0.f),vload4(i,w+2392),residual);
    float4 original=convert_float4((uchar4)(vload2(0,src+p),vload2(0,src+p+1280)));
    float4 estimate=center+32.f*residual;
    float4 result=original+clamp(0.78f*(estimate-original),-16.f,16.f);
    uchar4 packed=convert_uchar4_sat_rte(clamp(result,16.f,235.f));
    vstore2(packed.xy,0,dst+p);
    vstore2(packed.zw,0,dst+p+1280);
}
