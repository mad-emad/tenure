import { z } from "zod";
import type { CreateDepartmentRequest } from "@/lib/api/generated/model";

// The API's limits (02-rules/organization.md ORG-20), repeated for early feedback; the API stays
// the authority. Typed against the generated request, so an API change breaks this file.
export const departmentSchema = z.object({
  name: z.string().trim().min(1, "Enter a name.").max(100, "Use 100 characters or fewer."),
  description: z.string().trim().max(500, "Use 500 characters or fewer."),
}) satisfies z.ZodType<CreateDepartmentRequest>;

export type DepartmentFormValues = z.infer<typeof departmentSchema>;
