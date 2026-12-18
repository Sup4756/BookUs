import Image from "next/image";

export type SenaMood = "hello" | "focus" | "happy" | "oops" | "think" | "sleep";

export function Sena({ size = 120, eager = false }: { size?: number; mood?: SenaMood; eager?: boolean }) {
  return (
    <Image
      className="sena-character bookus-mascot"
      src="/bookus-mascot.png"
      width={size}
      height={Math.round(size * 246 / 280)}
      alt=""
      loading={eager ? "eager" : "lazy"}
      unoptimized
    />
  );
}
