import { cva, type VariantProps } from "class-variance-authority";
import { LoaderIcon } from "@solar-icons/react/linear/loader";
import { Slot } from "radix-ui";
import type { ComponentProps } from "react";
import { cn } from "@/lib/utils";
import { focusRing } from "./focus";

// The one button of 10-interface.md section 5: every button is 40 px tall, with its tap area
// grown to 44 px (A11Y-16), so buttons look and behave the same on every page. Only the
// variant changes its look; a call site adds layout classes (width, alignment), never a look.
export const buttonVariants = cva(
  [
    "relative inline-flex h-10 shrink-0 items-center justify-center gap-2 rounded-md px-4 text-sm font-medium whitespace-nowrap",
    "after:absolute after:-inset-0.5",
    // A press sinks the button to 97% for feedback; the colours ease, the scale springs back.
    "transition-[color,background-color,border-color,scale] duration-150 ease-out active:not-disabled:scale-97 disabled:pointer-events-none disabled:opacity-50",
    "[&_svg]:pointer-events-none [&_svg]:shrink-0 [&_svg:not([class*='size-'])]:size-4",
    // While a request runs the spinner stands in for the button's own leading icon.
    "aria-busy:[&_svg~svg]:hidden",
    focusRing,
  ],
  {
    variants: {
      variant: {
        default: "bg-primary text-primary-foreground hover:bg-primary/90",
        secondary: "bg-secondary text-secondary-foreground hover:bg-secondary/80",
        // A menu's trigger stays filled while its menu is open (`data-state=open`).
        outline:
          "border border-input bg-background hover:bg-accent hover:text-accent-foreground data-[state=open]:bg-accent",
        ghost: "hover:bg-accent hover:text-accent-foreground data-[state=open]:bg-accent",
        destructive: "bg-destructive text-destructive-foreground hover:bg-destructive/90",
        link: "text-primary underline-offset-4 hover:underline",
      },
    },
    defaultVariants: { variant: "default" },
  },
);

export type ButtonProps = ComponentProps<"button"> &
  VariantProps<typeof buttonVariants> & {
    asChild?: boolean;
    /** Shows a spinner and disables the button while a request runs. */
    pending?: boolean;
  };

export function Button({
  className,
  variant,
  asChild = false,
  pending = false,
  disabled,
  type,
  children,
  ...props
}: ButtonProps) {
  const classes = cn(buttonVariants({ variant }), className);
  if (asChild) {
    // A link styled as a button: Slot needs exactly one child, so no spinner.
    return (
      <Slot.Root data-slot="button" className={classes} {...props}>
        {children}
      </Slot.Root>
    );
  }
  return (
    <button
      data-slot="button"
      // A button submits only when it says so, so a dialog's buttons never submit a form by accident.
      type={type ?? "button"}
      className={classes}
      disabled={disabled === true || pending}
      aria-busy={pending || undefined}
      {...props}
    >
      {pending ? <LoaderIcon aria-hidden className="motion-safe:animate-spin" /> : null}
      {children}
    </button>
  );
}
