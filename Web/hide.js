import source from '../Assets/Shaders/Hide.hlsl?raw'

// Keep the material math identical in the URP and browser players.
const terms={float2:'vec2',float3:'vec3',float4:'vec4',lerp:'mix',frac:'fract',
  atan2:'atan',ddx:'dFdx',ddy:'dFdy'}
const glsl=source.replace(/\b(float[234]|lerp|frac|atan2|ddx|ddy)\b/g,term=>terms[term])

export function hide(shader){
  shader.vertexShader='attribute vec4 markings; varying vec4 hideMark;\n'+shader.vertexShader
    .replace('#include <begin_vertex>', '#include <begin_vertex>\n hideMark=markings;')
  shader.fragmentShader='varying vec4 hideMark;\n'+glsl+'\n'+shader.fragmentShader
    .replace('#include <normal_fragment_maps>',`#include <normal_fragment_maps>
      float sheen=1.;
      shadeHide(hideMark,-vViewPosition,normal,diffuseColor.rgb,sheen);
      specularStrength*=sheen;`)
}
