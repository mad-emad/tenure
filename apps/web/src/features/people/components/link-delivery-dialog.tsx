"use client";

import { CheckCircleIcon } from "@solar-icons/react/linear/check-circle";
import { CopyIcon } from "@solar-icons/react/linear/copy";
import { DateText } from "@/components/shared/format";
import { notify } from "@/components/shared/notify";
import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";

export type IssuedLink = {
  name: string;
  link: string;
  expiresAt: string | null;
};

async function copy(link: string) {
  await navigator.clipboard.writeText(link);
  notify.success("Link copied.");
}

// Without email delivery the Admin is shown each issued link once, to copy (02-rules/people.md
// PPL-22, 04-security.md SEC-22). The link is never stored in the browser.
export function LinkDeliveryDialog({
  title,
  links,
  onClose,
}: {
  title: string;
  links: IssuedLink[];
  onClose: () => void;
}) {
  return (
    <Dialog open onOpenChange={(open) => (open ? undefined : onClose())}>
      <DialogContent>
        <DialogHeader>
          <DialogTitle>{title}</DialogTitle>
          <DialogDescription>
            Email is not set up, so copy each link and send it yourself. It is shown only once.
          </DialogDescription>
        </DialogHeader>
        <ul className="flex flex-col gap-4">
          {links.map((item) => (
            <li key={item.link} className="flex flex-col gap-2">
              <span className="text-sm font-medium">{item.name}</span>
              <div className="flex gap-2">
                <Input readOnly value={item.link} aria-label={`Link for ${item.name}`} />
                <Button
                  variant="outline"
                  aria-label={`Copy the link for ${item.name}`}
                  onClick={() => void copy(item.link)}
                >
                  <CopyIcon aria-hidden />
                </Button>
              </div>
              {item.expiresAt !== null && (
                <span className="text-xs text-muted-foreground">
                  Expires <DateText value={item.expiresAt} show="dateTime" />
                </span>
              )}
            </li>
          ))}
        </ul>
        <div className="flex justify-end">
          <Button onClick={onClose}>
            <CheckCircleIcon aria-hidden />
            Done
          </Button>
        </div>
      </DialogContent>
    </Dialog>
  );
}
