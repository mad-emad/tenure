// expect: none
export function Logical({ open }: { open: boolean }): React.ReactNode {
  return (
    <div className="inset-x-0 mx-auto ms-2 me-2 gap-2 rounded-e-md border-s ps-4 pe-4 text-start">
      <span className="absolute left-1/2 -translate-x-1/2">{open ? "open" : "closed"}</span>
    </div>
  );
}
