// expect: tenure(logical-classes) x26
export function Physical(): React.ReactNode {
  return (
    <div>
      <p className="!mr-4 -ml-1 hover:mr-2 md:ml-2">margins</p>
      <p className="pr-1 dark:pl-3">padding</p>
      <p className="right-2 lg:left-0">inset</p>
      <p className="text-right sm:text-left">text</p>
      <p className="float-right clear-left clear-right md:float-left">float</p>
      <p className="border-r-2 border-l hover:border-l-4">border</p>
      <p className="rounded-l-md rounded-br rounded-bl-lg group-data-[open]:rounded-tr">rounded</p>
      <p className="scroll-ml-2 scroll-pr-4">scroll</p>
      <p className="origin-right origin-top-left">origin</p>
      <p className="md:space-x-4">space</p>
    </div>
  );
}
