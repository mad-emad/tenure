import { ConstructionIcon } from "lucide-react";
import { EmptyState } from "@/components/shared/empty-state";

// The history tab of a person's private profile (01-product.md M13, D79). A stub from the
// integrator: WP-18 replaces the body and keeps this name and props.
export function ActivityProfileTab(_props: { employeeId: string }) {
  return <EmptyState icon={ConstructionIcon} title="This section is not built yet." />;
}
