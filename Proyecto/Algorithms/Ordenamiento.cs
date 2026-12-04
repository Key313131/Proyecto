namespace Proyecto.Algorithms
{
    public static class Ordenamiento
    {
        public static bool EstaOrdenado<T>(T[] datos, Comparison<T> comparar)
        {
            for (int i = 1; i < datos.Length; i++)
            {
                if (comparar(datos[i - 1], datos[i]) > 0)
                {
                    return false;
                }
            }
            return true;
        }

        public static void Invertir<T>(T[] datos)
        {
            int i = 0;
            int j = datos.Length - 1;
            while (i < j)
            {
                Intercambiar(datos, i, j);
                i++;
                j--;
            }
        }

        
        public static void MergeSort<T>(T[] datos, Comparison<T> comparar)
        {
            if (datos.Length < 2)
            {
                return;
            }

            T[] auxiliar = new T[datos.Length];
            MergeSortRecursivo(datos, auxiliar, 0, datos.Length - 1, comparar);
        }

        private static void MergeSortRecursivo<T>(T[] datos, T[] auxiliar, int inicio, int fin, Comparison<T> comparar)
        {
            if (inicio >= fin)
            {
                return;     
            }

            int medio = inicio + (fin - inicio) / 2;
            MergeSortRecursivo(datos, auxiliar, inicio, medio, comparar);
            MergeSortRecursivo(datos, auxiliar, medio + 1, fin, comparar);
            Mezclar(datos, auxiliar, inicio, medio, fin, comparar);
        }

        private static void Mezclar<T>(T[] datos, T[] auxiliar, int inicio, int medio, int fin, Comparison<T> comparar)
        {
           
            if (comparar(datos[medio], datos[medio + 1]) <= 0)
            {
                return;
            }

            Array.Copy(datos, inicio, auxiliar, inicio, fin - inicio + 1);

            int izq = inicio;        
            int der = medio + 1;     
            int pos = inicio;       

            while (izq <= medio && der <= fin)
            {
                if (comparar(auxiliar[izq], auxiliar[der]) <= 0)
                {
                    datos[pos] = auxiliar[izq];
                    izq++;
                }
                else
                {
                    datos[pos] = auxiliar[der];
                    der++;
                }
                pos++;
            }


            while (izq <= medio)
            {
                datos[pos] = auxiliar[izq];
                izq++;
                pos++;
            }
        }

        private static void Intercambiar<T>(T[] datos, int a, int b)
        {
            T temporal = datos[a];
            datos[a] = datos[b];
            datos[b] = temporal;
        }
    }
}
