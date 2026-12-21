#include <cmath>
#include <algorithm>
// Orthographic depth buffer; flat shaded color is from the source texture at each triangle.
extern "C" void raster(int w,int h,int n,const float* xyz,const unsigned char* col,unsigned char* rgb,float* depth){
 for(int i=0;i<n;i++){
  auto a=xyz+9*i,b=a+3,c=a+6;
  float d=(b[1]-c[1])*(a[0]-c[0])+(c[0]-b[0])*(a[1]-c[1]);
  if(std::abs(d)<1e-9f)continue;
  int x0=std::max(0,(int)std::floor(std::min({a[0],b[0],c[0]}))), x1=std::min(w-1,(int)std::ceil(std::max({a[0],b[0],c[0]})));
  int y0=std::max(0,(int)std::floor(std::min({a[1],b[1],c[1]}))), y1=std::min(h-1,(int)std::ceil(std::max({a[1],b[1],c[1]})));
  for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
   float p=((b[1]-c[1])*(x+.5f-c[0])+(c[0]-b[0])*(y+.5f-c[1]))/d;
   float q=((c[1]-a[1])*(x+.5f-c[0])+(a[0]-c[0])*(y+.5f-c[1]))/d;
   float r=1-p-q;
   if(p<0||q<0||r<0)continue;
   float z=p*a[2]+q*b[2]+r*c[2];int k=y*w+x;
   if(z>depth[k]){depth[k]=z;for(int j=0;j<3;j++)rgb[k*3+j]=col[i*3+j];}
  }
 }
}
